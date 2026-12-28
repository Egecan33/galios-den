using System;
using System.Collections;
using System.Collections.Generic;
using GaliosDen.Core.Live;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Locale;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Story;
using GaliosDen.Game.Art;
using GaliosDen.Game.Characters;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>What the summary shows about a finished run, filled by the director from the run.</summary>
    public struct RunEnd
    {
        public bool Escaped;
        public int Floor;
        public int GoldCarried;
        public int Kills;
        public string Killer;
        public GameModeId Mode;

        /// <summary>Den events the run met.</summary>
        public int Events;

        /// <summary>The gold those events gave (or, below zero, took).</summary>
        public int EventGold;

        /// <summary>Times the descent was continued after the game closed (unity/DESIGN.md, "Continuing a descent").</summary>
        public int Resumes;
    }

    /// <summary>
    /// The end of a run. A 3D picture first (<see cref="EndScenes"/>): the grave
    /// with the floor and the killer cut into its stone, or the heir walking out
    /// into the morning with the gold. ESCAPED or FALLEN is written across its
    /// foot, then the heir's story line, the four numbers landing one after the
    /// other, then what the run earned the family: feats, heirlooms, records,
    /// unlocks. The picture takes whatever height the lines leave it.
    /// </summary>
    public sealed class RunSummaryView : MonoBehaviour, IPointerClickHandler
    {
        private UiContext _ui;
        private RectTransform _root;
        private CanvasGroup _group;
        private RectTransform _panel;
        private TextMeshProUGUI _banner;
        private TextMeshProUGUI _heir;
        private TextMeshProUGUI _story;
        private readonly RollingNumber[] _numbers = new RollingNumber[4];
        private readonly TextMeshProUGUI[] _labels = new TextMeshProUGUI[4];
        private readonly RectTransform[] _cells = new RectTransform[4];
        private readonly RectTransform[] _rules = new RectTransform[3];
        private RectTransform _extras;
        private readonly List<GameObject> _extraRows = new List<GameObject>();
        private readonly List<string> _extraTexts = new List<string>();

        /// <summary>Most lines under the numbers: what fits between them and the live strip above the button at 1080x1920.</summary>
        private const int MaxExtras = 7;

        /// <summary>The height a line takes, and what a line that wraps takes on top.</summary>
        private const float RowStep = 76f, WrapStep = 22f;

        /// <summary>The picture's height: what is left over, between these two.</summary>
        private const float LeastPicture = 360f, MostPicture = 1180f;

        /// <summary>Where the parts stand from the picture's foot down; the banner lies across the foot itself.</summary>
        private const float BannerY = 34f, HeirY = -68f, StoryY = -150f, NumbersY = -314f, ExtrasY = -428f;

        private const float NumbersHeight = 196f;

        private const float LiveY = 236f + 118f, LiveHeight = 220f;

        private RectTransform _extrasPlate;
        private CanvasGroup _plateGroup;
        private readonly List<CanvasGroup> _extraGroups = new List<CanvasGroup>();
        private readonly List<Vector2> _extraSpots = new List<Vector2>();
        private float _foot;
        private float _spare;

        private SceneStage _picture;
        private Image _pictureFoot;
        private readonly TextMeshProUGUI[] _carved = new TextMeshProUGUI[4];
        private readonly CanvasGroup[] _cellGroups = new CanvasGroup[4];
        private Coroutine _landing;
        private bool _escaped;
        private float _shownAt;
        private bool _skipped;

        /// <summary>The lines under the numbers, top to bottom, as shown (rich text).</summary>
        public IReadOnlyList<string> Lines => _extraTexts;

        /// <summary>The line that says what stayed on the body, when a fall left gear there: the Body lesson points at it.</summary>
        public RectTransform BodyRow { get; private set; }

        /// <summary>The line that names the gear that broke, when some did: the Durability lesson points at it.</summary>
        public RectTransform BrokeRow { get; private set; }
        private CarvedButton _continue;
        private Image _glow;

        // The live strip: Renown and House Rank, deeds moved, a board climbed.
        private RectTransform _live;
        private CanvasGroup _liveGroup;
        private TextMeshProUGUI _renown, _rank, _deeds, _boardLine;
        private FillBar _rankBar;
        private Coroutine _boardWork;
        private Progression _family;

        /// <summary>The board line of the live strip ("Knight, today: 3rd, up from 7th").</summary>
        public string BoardLine => _boardLine != null ? _boardLine.text : string.Empty;

        /// <summary>The Renown line of the live strip.</summary>
        public string RenownLine => _renown != null ? _renown.text : string.Empty;

        /// <summary>The family the live strip reads its boards from (set by the director).</summary>
        public void Bind(Progression family) => _family = family;

        public event Action Continue;

        /// <summary>SHARE pressed: the director draws the picture and opens its sheet.</summary>
        public event Action ShareRequested;

        /// <summary>The run on show and its heir (null for a run without one).</summary>
        public RunEnd End { get; private set; }

        public Heir Heir { get; private set; }

        /// <summary>The years that passed at home between the descent and this screen.</summary>
        public int YearsSince { get; private set; }

        private CarvedButton _share;

        /// <summary>The SHARE button; null where a picture can go nowhere.</summary>
        public CarvedButton ShareButton => _share;

        public bool Visible => _root.gameObject.activeSelf;
        public CarvedButton ContinueButton => _continue;

        /// <summary>The row listing the bounties this run paid, when it paid any (the bounty lesson spotlights it).</summary>
        public RectTransform BountyRow { get; private set; }

        /// <summary>The row that says how many years passed at home with this descent; null when none did.</summary>
        public RectTransform YearsRow { get; private set; }

        /// <summary>The row of the ledger page found with this descent; a tap opens it. Null when none was.</summary>
        public RectTransform PageRow { get; private set; }

        /// <summary>The page itself, held up over the summary; made when one is first read.</summary>
        public LedgerSheet PageSheet { get; private set; }

        /// <summary>A page of the ledger is being read (null: it was put down again).</summary>
        public event Action<LedgerPage> Reading;

        public static RunSummaryView Create(UiContext ui, Transform parent)
        {
            var root = UiKit.Stretch(parent, "RunSummary");
            SafeAreaFitter.Fit(root);
            UiKit.SubCanvas(root, true);
            var view = root.gameObject.AddComponent<RunSummaryView>();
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
            chrome.Scrim(_root, "Scrim", 0.86f);
            BuildPicture();
            _glow = chrome.Sprite(_root, "Glow", UiArt.Glow, new Vector2(0.5f, 1f), new Vector2(0, -300), new Vector2(1500, 700), new Color(1f, 0.75f, 0.3f, 0.25f));

            var top = new Vector2(0.5f, 1f);
            _banner = type.Text(_root, "Banner", "ESCAPED", TextStyle.Title, top, new Vector2(0, BannerY), new Vector2(1000, 160));
            _banner.textWrappingMode = TextWrappingModes.NoWrap;
            _banner.enableAutoSizing = true;
            _banner.fontSizeMin = 60;
            _banner.fontSizeMax = 132;
            _heir = type.Text(_root, "Heir", "", TextStyle.Subheading, top, new Vector2(0, HeirY), new Vector2(1000, 60));
            _heir.textWrappingMode = TextWrappingModes.NoWrap;
            _heir.enableAutoSizing = true;
            _heir.fontSizeMin = UiSpace.MinText;
            _heir.fontSizeMax = 46;
            _heir.color = TypeKit.Ivory;
            _story = type.Text(_root, "Story", "", TextStyle.LoreItalic, top, new Vector2(0, StoryY), new Vector2(940, 112));
            TextPipe.On(_story).Tied = true;
            _story.color = TypeKit.Parchment;
            // A long life (two bosses, loot, a killer's name) shrinks to its place between the name and the numbers.
            _story.enableAutoSizing = true;
            _story.fontSizeMax = _story.fontSize;
            _story.fontSizeMin = 26f;

            _panel = chrome.Panel(_root, "Numbers", top, new Vector2(0, NumbersY), new Vector2(1000, NumbersHeight));
            string[] names = { "FLOOR", "GOLD CARRIED", "GOLD BANKED", "KILLS" };
            for (int i = 0; i < 4; i++)
            {
                float x = (i - 1.5f) * 240f;
                if (i > 0) _rules[i - 1] = Rule(_panel, new Vector2(x - 120f, 0f), 150f, 90f);
                var cell = UiKit.Rect(_panel, "Cell", new Vector2(0.5f, 0.5f), new Vector2(x, 0f), new Vector2(236, NumbersHeight - 20f));
                _cells[i] = cell;
                _cellGroups[i] = cell.gameObject.AddComponent<CanvasGroup>();
                var number = type.Text(cell, "Value", "0", TextStyle.Number, new Vector2(0.5f, 0.5f), new Vector2(0, 38), new Vector2(232, 88));
                number.enableAutoSizing = true;
                number.fontSizeMax = 78;
                number.fontSizeMin = 44;
                number.textWrappingMode = TextWrappingModes.NoWrap;
                _ui.Type.Gold(number, glow: false);
                _numbers[i] = RollingNumber.On(number);
                // Two words stand on two lines, so four numbers fit side by side in every language.
                _labels[i] = type.Text(cell, "Label", names[i], TextStyle.Label, new Vector2(0.5f, 0.5f), new Vector2(0, -44), new Vector2(228, 72), TextAlignmentOptions.Top);
                _labels[i].color = TypeKit.Parchment;
                _labels[i].fontSize = UiSpace.MinText;
                _labels[i].characterSpacing = 2f;
                _labels[i].lineSpacing = -14f;
            }

            // One plate carries every line, so none of them is read off the bare room behind the summary.
            _extrasPlate = chrome.Panel(_root, "ExtrasPlate", top, new Vector2(0, ExtrasY), new Vector2(1000, 200), PanelStyle.Row);
            _extrasPlate.pivot = new Vector2(0.5f, 1f);
            _plateGroup = _extrasPlate.gameObject.AddComponent<CanvasGroup>();
            _plateGroup.blocksRaycasts = false;
            _extras = UiKit.Rect(_root, "Extras", top, new Vector2(0, ExtrasY), new Vector2(1000, 600), new Vector2(0.5f, 1f));
            BuildLive();
            bool shares = GaliosDen.Game.Platform.DeviceFiles.Current.TakesPictures;
            _continue = chrome.Button(_root, "Continue", "CONTINUE", new Vector2(0.5f, 0f), new Vector2(shares ? -(1000f - ContinueWidth) * 0.5f : 0f, 150),
                new Vector2(shares ? ContinueWidth : 860f, 140), ButtonKind.Primary, () =>
            {
                _ui.Play(UiCue.Click);
                Continue?.Invoke();
            }, IconId.ChevronRight);
            if (!shares) return;
            // Beside the way on, smaller and quieter: it is there for who wants it.
            _share = chrome.Button(_root, "Share", "SHARE", new Vector2(0.5f, 0f), new Vector2((1000f - ShareWidth) * 0.5f, 150), new Vector2(ShareWidth, 140), ButtonKind.Secondary, () =>
            {
                _ui.Play(UiCue.Click);
                ShareRequested?.Invoke();
            }, IconId.Share);
            _share.StackIcon(56f);
        }

        /// <summary>The two buttons share the numbers' width.</summary>
        private const float ShareWidth = 224f, ContinueWidth = 1000f - ShareWidth - 24f;

        public void Show(RunEnd end, RunSummary summary, Heir heir)
        {
            End = end;
            Heir = heir;
            YearsSince = summary != null ? summary.YearsPassed : 0;
            // It keeps its place in the canvas: lesson cards, toasts and the fade to black are drawn over it.
            _root.gameObject.SetActive(true);
            _ui.Play(UiCue.Reveal);

            _banner.text = end.Escaped ? "ESCAPED" : "FALLEN";
            if (end.Escaped) _ui.Type.Gold(_banner);
            else _ui.Type.Tinted(_banner, UiColors.Danger);
            _glow.color = end.Escaped ? new Color(1f, 0.75f, 0.3f, 0.2f) : new Color(0.9f, 0.15f, 0.2f, 0.2f);
            MagicText.On(_banner).SpellIn(0.07f, true, 10f, 0.4f);

            var info = ModeCatalog.Get(end.Mode);
            _heir.text = heir != null ? heir.Title : info.Name;
            // The heir's own story is told where the descent is part of it; a side mode tells what happened there.
            string story = info.Rules.EndsHeir && summary != null && !string.IsNullOrEmpty(summary.Story) ? summary.Story
                : end.Escaped && info.Rules.BossRushSequence.Count > 0 ? "Beat the four bosses back to back."
                : end.Escaped ? $"Climbed out of floor {end.Floor} with {end.GoldCarried} gold."
                : $"Fell to {(string.IsNullOrEmpty(end.Killer) ? "the den" : end.Killer)} on floor {end.Floor}.";
            _story.text = story;
            MagicText.On(_story).SpellIn(0.012f, false, 0f, 0.2f);

            int banked = summary != null ? summary.GoldBanked : end.Escaped ? end.GoldCarried : 0;
            _labels[2].text = summary != null && summary.VaultKept > 0 ? "SENT HOME" : "GOLD BANKED";
            LayCells();

            // The lines come first, the picture takes the height they leave.
            float height = _root.rect.height;
            float floor = (HasLive(summary) ? LiveY + LiveHeight * 0.5f : _continue.Rect.anchoredPosition.y + 70f) + UiSpace.M;
            _spare = height - LeastPicture + ExtrasY - floor - 24f - MaxExtras * RowStep;

            BuildExtras(end, summary, heir);
            float lines = _extraRows.Count > 0 ? _extrasPlate.sizeDelta.y : 0f;
            _foot = -Mathf.Clamp(height + ExtrasY - floor - lines, LeastPicture, MostPicture);
            _banner.rectTransform.anchoredPosition = new Vector2(0, _foot + BannerY);
            _heir.rectTransform.anchoredPosition = new Vector2(0, _foot + HeirY);
            _story.rectTransform.anchoredPosition = new Vector2(0, _foot + StoryY);
            _glow.rectTransform.anchoredPosition = new Vector2(0, _foot + BannerY);
            _extras.anchoredPosition = new Vector2(0, _foot + ExtrasY - 12f);
            _extrasPlate.anchoredPosition = new Vector2(0, _foot + ExtrasY);
            _panel.anchoredPosition = new Vector2(0, _foot + NumbersY);
            ShowPicture(end, summary, heir);
            _extrasPlate.gameObject.SetActive(_extraRows.Count > 0);
            ShowLive(summary);
            _shownAt = Time.unscaledTime;
            _skipped = false;

            _continue.SetLabel(summary != null && summary.ChildrenAwait ? "THE FAMILY GROWS" : "BACK TO THE HALL");
            _continue.SetIcon(summary != null && summary.ChildrenAwait ? IconId.Family : IconId.Manor);
            Motion.Fade(_group, 0f, 1f, 0.3f);
            Motion.Scale(_continue.Rect, 0.5f, 1f, 0.4f, Ease.OutBack, 1.3f);
            if (_share != null) Motion.Scale(_share.Rect, 0.5f, 1f, 0.4f, Ease.OutBack, 1.4f);
            Motion.Fade(_plateGroup, 0f, 1f, 0.3f, Ease.OutCubic, FirstLine - 0.1f);
            if (_landing != null) StopCoroutine(_landing);
            _landing = StartCoroutine(Land(new[] { end.Floor, end.GoldCarried, banked, end.Kills }));
        }

        /// <summary>A tap anywhere but the button: the lines stop arriving one by one and all stand there.</summary>
        public void OnPointerClick(PointerEventData eventData) => Skip();

        /// <summary>Ends the entrance at once (a tap while the lines still come in).</summary>
        public void Skip()
        {
            // The tap that ended the fight must not also skip what it earned.
            if (_skipped || !Visible || Time.unscaledTime - _shownAt < 0.3f) return;
            _skipped = true;
            MagicText.On(_banner).Finish();
            MagicText.On(_story).Finish();
            if (_landing != null) StopCoroutine(_landing);
            _landing = null;
            for (int i = 0; i < _numbers.Length; i++)
            {
                _numbers[i].Set(_values[i], false);
                Settle(_cells[i], _cells[i].anchoredPosition);
                Settle(_cellGroups[i]);
            }

            Settle(_panel, new Vector2(0, _foot + NumbersY));
            Settle(_continue.Rect, _continue.Rect.anchoredPosition);
            if (_share != null) Settle(_share.Rect, _share.Rect.anchoredPosition);
            Settle(_plateGroup);
            for (int i = 0; i < _extraGroups.Count; i++)
            {
                Settle(_extraGroups[i]);
                Settle((RectTransform)_extraRows[i].transform, _extraSpots[i]);
            }

            if (!_live.gameObject.activeSelf) return;
            Settle(_liveGroup);
            Settle(_live, new Vector2(0, LiveY));
        }

        /// <summary>When the first line under the numbers comes in: after the fourth number has landed.</summary>
        private const float FirstLine = 1.5f;

        private const float LandFrom = 0.45f, LandStep = 0.24f;

        private readonly int[] _values = new int[4];

        /// <summary>
        /// The numbers in order: each drops onto the plate from above it, counts up, and the plate
        /// gives a little under its weight.
        /// </summary>
        private IEnumerator Land(int[] values)
        {
            for (int i = 0; i < _numbers.Length; i++)
            {
                _values[i] = values[i];
                Motion.Kill(_cells[i]);
                Motion.Kill(_cellGroups[i]);
                _cells[i].localScale = Vector3.one;
                _cellGroups[i].alpha = 0f;
                _numbers[i].Set(0, false);
            }

            yield return new WaitForSecondsRealtime(LandFrom);
            var rest = new Vector2(0, _foot + NumbersY);
            for (int i = 0; i < _numbers.Length; i++)
            {
                const float fall = 0.13f;
                Motion.Fade(_cellGroups[i], 0f, 1f, 0.08f);
                if (!Motion.Reduced) Motion.Scale(_cells[i], 1.55f, 1f, fall, Ease.InCubic);
                _numbers[i].Roll(0, values[i], 0.05f);
                yield return new WaitForSecondsRealtime(fall);
                _ui.Play(i == 1 || i == 2 ? UiCue.Coin : UiCue.Tab);
                if (!Motion.Reduced)
                {
                    Motion.Move(_panel, rest - new Vector2(0f, 11f), rest, 0.2f, Ease.OutCubic);
                    Motion.Punch(_cells[i], 0.05f, 0.18f);
                }

                yield return new WaitForSecondsRealtime(LandStep - fall);
            }

            _landing = null;
        }

        private static void Settle(RectTransform rt, Vector2 spot)
        {
            Motion.Kill(rt);
            rt.localScale = Vector3.one;
            rt.anchoredPosition = spot;
        }

        private static void Settle(CanvasGroup group)
        {
            Motion.Kill(group);
            group.alpha = 1f;
        }

        /// <summary>A hairline that fades out at both ends, between the four numbers.</summary>
        private RectTransform Rule(RectTransform parent, Vector2 at, float length, float degrees)
        {
            var line = _ui.Chrome.Sprite(parent, "Rule", UiArt.Highlight, new Vector2(0.5f, 0.5f), at, new Vector2(length, 3f), UiColors.GoldFaint);
            line.rectTransform.localRotation = Quaternion.Euler(0, 0, degrees);
            return line.rectTransform;
        }

        private const float NumbersWidth = 964f, CellPad = 26f;

        /// <summary>
        /// Four cells as wide as their words ask for, and what is left over shared between them: a
        /// long word (HEIMGESCHICKT) takes room from a short neighbour instead of being cut in two.
        /// </summary>
        private void LayCells()
        {
            var widths = new float[_cells.Length];
            float sum = 0f;
            for (int i = 0; i < _cells.Length; i++)
            {
                float widest = 170f;
                foreach (string word in Loc.Translate(_labels[i].text).Split(' ')) widest = Mathf.Max(widest, _labels[i].GetPreferredValues(word).x);
                sum += widths[i] = widest + CellPad;
            }

            // A label that could stand on one line gets the room for it, when the row has room for all of them.
            var whole = new float[_cells.Length];
            float wholeSum = 0f;
            for (int i = 0; i < _cells.Length; i++)
                wholeSum += whole[i] = Mathf.Max(widths[i], _labels[i].GetPreferredValues(Loc.Translate(_labels[i].text)).x + CellPad + 14f);
            if (wholeSum <= NumbersWidth)
            {
                widths = whole;
                sum = wholeSum;
            }

            float spare = (NumbersWidth - sum) / _cells.Length, left = -NumbersWidth * 0.5f;
            for (int i = 0; i < _cells.Length; i++)
            {
                float width = widths[i] + spare;
                _cells[i].anchoredPosition = new Vector2(left + width * 0.5f, 0f);
                _cells[i].sizeDelta = new Vector2(width - 4f, _cells[i].sizeDelta.y);
                _labels[i].rectTransform.sizeDelta = new Vector2(width - 10f, _labels[i].rectTransform.sizeDelta.y);
                if (i > 0) _rules[i - 1].anchoredPosition = new Vector2(left, 0f);
                left += width;
            }
        }

        // ---------- The picture ----------

        /// <summary>The words under the four numbers (tests read them).</summary>
        public IReadOnlyList<TextMeshProUGUI> NumberLabels => _labels;

        /// <summary>The picture over the banner (tests read it).</summary>
        public SceneStage Picture => _picture;

        /// <summary>What is cut into the headstone: the floor and the killer's name; empty after an escape.</summary>
        public string Carving => _escaped || !_carved[1].gameObject.activeSelf ? string.Empty : _carved[1].text + (_carved[3].gameObject.activeSelf ? "\n" + _carved[3].text : string.Empty);

        private void BuildPicture()
        {
            var ink = new Color(0.02f, 0.01f, 0.04f);
            _picture = SceneStage.Create(_root, "Picture", new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1080, LeastPicture));
            _picture.Rect.anchorMin = new Vector2(0f, 1f);
            _picture.Rect.anchorMax = new Vector2(1f, 1f);

            // Cut words: a pale lower edge first, the dark letter over it.
            for (int i = 0; i < _carved.Length; i++)
            {
                bool dark = i % 2 == 1;
                var word = _ui.Type.Text(_picture.Rect, dark ? "Carved" : "CarvedEdge", "", TextStyle.Subheading, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400, 60));
                word.textWrappingMode = TextWrappingModes.NoWrap;
                word.color = dark ? Palette.Hex(0x2B2340) : new Color(0.86f, 0.83f, 0.96f, 0.6f);
                word.characterSpacing = 1f;
                _carved[i] = word;
            }

            _pictureFoot = _ui.Chrome.Sprite(_picture.Rect, "Foot", UiArt.Fade, new Vector2(0.5f, 0f), Vector2.zero, Vector2.zero, ink);
            var foot = _pictureFoot.rectTransform;
            foot.anchorMin = Vector2.zero;
            foot.anchorMax = new Vector2(1f, 0f);
            foot.pivot = new Vector2(0.5f, 0f);
            foot.offsetMin = new Vector2(-4f, -4f);
            foot.offsetMax = new Vector2(4f, 250f);
        }

        private void ShowPicture(RunEnd end, RunSummary summary, Heir heir)
        {
            _escaped = end.Escaped;
            float tall = -_foot;
            var rect = _picture.Rect;
            rect.sizeDelta = new Vector2(0f, tall);
            rect.anchoredPosition = new Vector2(0f, -tall * 0.5f);
            float aspect = Mathf.Max(100f, rect.rect.width) / tall;
            var crest = _ui.Chrome.Crest;
            foreach (var word in _carved) word.gameObject.SetActive(!end.Escaped);
            if (end.Escaped)
            {
                var spec = heir != null ? new HeroSpec(heir.Class, heir.Genes, heir.Look) : HeroSpec.Default;
                EndScenes.Morning(_picture, spec, heir != null && _family != null ? _family.Gear.Loadout : null, end.GoldCarried, crest);
                EndScenes.FrameMorning(_picture, aspect);
                return;
            }

            GearLook? helmet = null, weapon = null;
            if (summary != null)
            {
                // What the heir wore when they fell lies here; a class's plain kit stands in for an empty slot.
                foreach (var item in summary.GearLeftEquipped) Lay(item, ref helmet, ref weapon);
                foreach (var item in summary.GearBroke) Lay(item, ref helmet, ref weapon);
            }

            if (_family != null && heir != null)
            {
                foreach (var item in _family.Gear.Loadout) Lay(item, ref helmet, ref weapon);
            }

            EndScenes.Grave(_picture, heir != null ? heir.Class : HeroClassId.Knight, helmet, weapon, crest);
            EndScenes.FrameGrave(_picture, aspect);
            Carve(end);
        }

        private static void Lay(GearItem item, ref GearLook? helmet, ref GearLook? weapon)
        {
            if (item == null) return;
            if (item.Slot == GearSlot.Helm) helmet ??= GearLook.Of(item);
            else if (item.Slot == GearSlot.Weapon) weapon ??= GearLook.Of(item);
        }

        /// <summary>Cuts the floor and the killer into the stone, as large as the face allows; a name that would be too small to read is left to the line below.</summary>
        private void Carve(RunEnd end)
        {
            float room = _picture.Place(EndScenes.StoneFace + new Vector3(EndScenes.StoneWidth * 0.5f, 0, 0)).x - _picture.Place(EndScenes.StoneFace - new Vector3(EndScenes.StoneWidth * 0.5f, 0, 0)).x;
            string[] words = { "FLOOR " + end.Floor, end.Killer ?? string.Empty };
            for (int w = 0; w < 2; w++)
            {
                float most = room * (w == 0 ? 0.2f : 0.15f);
                var label = _carved[w * 2 + 1];
                label.fontSize = 100f;
                float wide = Mathf.Max(1f, TextPipe.Preferred(label, words[w], 4000f, 200f).x);
                float size = Mathf.Min(most, 100f * room * 0.94f / wide);
                bool fits = words[w].Length > 0 && size >= UiSpace.MinText;
                for (int layer = 0; layer < 2; layer++)
                {
                    var word = _carved[w * 2 + layer];
                    word.gameObject.SetActive(fits);
                    word.text = words[w];
                    word.fontSize = size;
                    word.rectTransform.sizeDelta = new Vector2(room * 1.02f, size * 1.4f);
                }
            }

            _picture.Shot += FollowStone;
            FollowStone();
        }

        /// <summary>The words stay on the stone while the camera drifts.</summary>
        private void FollowStone()
        {
            bool named = _carved[3].gameObject.activeSelf;
            for (int i = 0; i < _carved.Length; i++)
            {
                if (!_carved[i].gameObject.activeSelf) continue;
                float up = i < 2 ? (named ? 0.2f : 0.02f) : -0.22f;
                float lip = _carved[i].fontSize * 0.045f;
                _carved[i].rectTransform.anchoredPosition = _picture.Place(EndScenes.StoneFace + new Vector3(0f, up, 0f)) - (i % 2 == 0 ? new Vector2(-lip * 0.6f, lip) : Vector2.zero);
            }
        }

        private void BuildLive()
        {
            _live = _ui.Chrome.Panel(_root, "Live", new Vector2(0.5f, 0f), new Vector2(0, LiveY), new Vector2(1000, LiveHeight), PanelStyle.Row);

            _liveGroup = _live.gameObject.AddComponent<CanvasGroup>();
            _liveGroup.blocksRaycasts = false;
            var left = new Vector2(0, 1);
            _ui.Chrome.Medallion(_live, "Laurel", left, new Vector2(82, -82), 104, IconId.Laurel, Palette.Hex(0x4A3A22), UiColors.Gold);
            _renown = _ui.Type.Text(_live, "Renown", "", TextStyle.Number, left, new Vector2(82, -164), new Vector2(150, 44));
            _renown.fontSize = 36;
            _renown.color = UiColors.Gold;
            _rank = _ui.Type.Text(_live, "Rank", "", TextStyle.BodyStrong, left, new Vector2(164 + 220, -46), new Vector2(440, 48), TextAlignmentOptions.Left);
            _rank.textWrappingMode = TextWrappingModes.NoWrap;
            _rank.enableAutoSizing = true;
            _rank.fontSizeMin = UiSpace.MinText;
            _rank.fontSizeMax = 36;
            _rank.color = TypeKit.Ivory;
            _rankBar = FillBar.Create(_ui.Chrome, _live, "RankBar", left, new Vector2(620 + 174, -46), new Vector2(348, 22), UiColors.Gold);
            _deeds = _ui.Type.Text(_live, "Deeds", "", TextStyle.Caption, left, new Vector2(164 + 402, -108), new Vector2(804, 44), TextAlignmentOptions.Left);
            _deeds.fontSize = UiSpace.MinText;
            _deeds.color = TypeKit.Parchment;
            _deeds.textWrappingMode = TextWrappingModes.NoWrap;
            _deeds.enableAutoSizing = true; // a long deed shrinks a little before its last words are cut
            _deeds.fontSizeMin = 24f;
            _deeds.fontSizeMax = UiSpace.MinText;
            _deeds.overflowMode = TextOverflowModes.Ellipsis;
            _boardLine = _ui.Type.Text(_live, "Board", "", TextStyle.Caption, left, new Vector2(164 + 402, -164), new Vector2(804, 44), TextAlignmentOptions.Left);
            _boardLine.fontSize = UiSpace.MinText;
            _boardLine.color = TypeKit.Parchment;
            _boardLine.textWrappingMode = TextWrappingModes.NoWrap;
            _boardLine.enableAutoSizing = true; // a long board name and a long house name shrink a little before anything is cut
            _boardLine.fontSizeMin = 24f;
            _boardLine.fontSizeMax = UiSpace.MinText;
            _boardLine.overflowMode = TextOverflowModes.Ellipsis;
            _live.gameObject.SetActive(false);
        }

        private static bool HasLive(RunSummary summary)
        {
            var live = summary?.Live;
            return live != null && live != LiveRunResult.Empty && (live.Renown > 0 || live.Deeds.Count > 0 || live.Boards.Count > 0);
        }

        private void ShowLive(RunSummary summary)
        {
            if (_boardWork != null) StopCoroutine(_boardWork);
            _boardWork = null;
            var live = summary?.Live;
            bool show = HasLive(summary);
            _live.gameObject.SetActive(show);
            if (!show) return;

            _renown.text = "+" + live.Renown;
            int gained = live.RankAfter - live.RankBefore;
            _rank.text = gained > 0 ? $"HOUSE RANK {live.RankAfter}  ·  UP {gained}!" : "House Rank " + live.RankAfter;
            _rank.color = gained > 0 ? UiColors.Gold : TypeKit.Ivory;
            float share = 1f;
            if (_family != null)
            {
                var (into, need) = _family.Live.RankProgress;
                share = into / (float)Mathf.Max(1, need);
            }

            _rankBar.Set(gained > 0 ? 0f : Mathf.Max(0f, share - 0.15f), true);
            _rankBar.Set(share);
            if (gained > 0) _ui.Play(UiCue.RankUp);

            int done = 0, moved = 0;
            string doneText = null;
            foreach (var d in live.Deeds)
            {
                if (d.Completed)
                {
                    done++;
                    doneText ??= d.Deed.Text;
                }
                else if (d.After > d.Before) moved++;
            }

            _deeds.text = done > 0 ? (done == 1 ? "Deed done: " + doneText + ". Claim it in Today." : done + " deeds done. Claim them in Today.")
                : moved > 0 ? (moved == 1 ? "A deed moved forward" : moved + " deeds moved forward")
                : "No deed moved this run";
            _deeds.color = done > 0 ? UiColors.Gold : TypeKit.Parchment;
            if (done > 0) _ui.Play(UiCue.Deed);

            _boardLine.text = string.Empty;
            BoardMove best = null;
            foreach (var move in live.Boards)
            {
                if (!move.NewBest) continue;
                if (best == null || move.Board.Kind == BoardKind.ClassDaily) best = move;
            }

            if (best != null && _family != null && best.Board.Kind != BoardKind.DailyDen) _boardWork = StartCoroutine(Climb(best));
            else if (live.Boards.Count > 0 && best == null) _boardLine.text = "No new best on the boards this time";

            Motion.Fade(_liveGroup, 0f, 1f, 0.3f, Ease.OutCubic, 1.1f);
            Motion.Move(_live, new Vector2(0, LiveY - 30f), new Vector2(0, LiveY), 0.35f, Ease.OutBackSoft, 1.1f);
        }

        /// <summary>Works out where the run put the house on its board, a rival a frame, then says it.</summary>
        private IEnumerator Climb(BoardMove move)
        {
            _boardLine.text = "Counting the rival houses...";
            var local = LiveBoards.Local(_family);
            while (!local.WarmOne(move.Board)) yield return null;
            var field = local.Field(move.Board);
            var ranked = local.Board(move.Board);
            int after = BoardRanking.RankOf(ranked, _family.Live.PlayerId);
            int before = 0;
            if (move.Before > 0)
            {
                before = 1;
                foreach (var e in field) if (e.Score > move.Before) before++;
            }

            string passed = null;
            int count = 0;
            foreach (var e in field)
            {
                if (e.Score >= move.Before && e.Score < move.Entry.Score)
                {
                    count++;
                    passed ??= e.House;
                }
            }

            string news = before > after ? ", up from " + LiveBoards.Ordinal(before) : before == 0 ? ", a new place" : string.Empty;
            if (count > 0) news += count == 1 ? ", passed " + passed : $", passed {count} houses";

            // "Weekly: 3rd" alone has no fixed words for the sink to match, so its two parts are joined for it.
            string where = news.Length > 0 ? move.Board.Title + ": " + LiveBoards.Ordinal(after) + news : Loc.Join(": ", new[] { move.Board.Title, LiveBoards.Ordinal(after) });
            _boardLine.text = where;
            _boardLine.color = UiColors.Gold;
            if (count > 0) _ui.Play(UiCue.Overtaken);
            _boardWork = null;
        }

        public void Hide()
        {
            if (!_root.gameObject.activeSelf) return;
            _picture.Clear();
            _root.gameObject.SetActive(false);
        }

        private void BuildExtras(RunEnd end, RunSummary summary, Heir heir)
        {
            foreach (var go in _extraRows) Destroy(go);
            _extraRows.Clear();
            _extraGroups.Clear();
            _extraSpots.Clear();
            _extraTexts.Clear();
            BountyRow = null;
            YearsRow = null;
            PageRow = null;
            BodyRow = null;
            BrokeRow = null;
            float y = 0f;
            int n = 0;
            if (!end.Escaped && !string.IsNullOrEmpty(end.Killer)) Extra(ref y, ref n, IconId.Skull, UiColors.Danger, "Felled by " + end.Killer);
            EventsLine = EventsText(end);
            if (EventsLine != null) Extra(ref y, ref n, IconId.Book, end.EventGold < 0 ? UiColors.Danger : UiColors.Gold, EventsLine);
            if (end.Resumes > 0) Extra(ref y, ref n, IconId.Descend, UiColors.Parchment, ResumedText(end.Resumes));
            if (summary != null)
            {
                // The years of the descent: the Hall's year jumps by this much, and the chronicle tells the rest.
                YearsRow = summary.YearsLine != null ? Extra(ref y, ref n, IconId.Family, UiColors.Parchment, summary.YearsLine) : null;
                if (summary.GoldLost > 0 && !end.Escaped) Extra(ref y, ref n, IconId.Coin, UiColors.Danger, $"{summary.GoldLost} gold lost in the den" + (summary.VaultKept > 0 ? $", {summary.VaultKept} still came home" : ""));
                PactExtras(ref y, ref n, end, summary);
                GearLines(ref y, ref n, summary, heir);
                StoryLines(ref y, ref n, summary);
                if (summary.SagaEnded) Extra(ref y, ref n, IconId.Crown, UiColors.Gold, "The First Keeper falls. The saga is ended.");
                if (summary.NewBestScore) Extra(ref y, ref n, IconId.Star, UiColors.Gold, $"New best score: {summary.Score}");
                if (summary.NewDeepestFloor) Extra(ref y, ref n, IconId.Descend, UiColors.Gold, $"Deepest floor yet: {end.Floor}");
                if (summary.NewDailyBest) Extra(ref y, ref n, IconId.Daily, UiColors.Gold, "Best run of today's den");
                if (summary.Mode == GameModeId.DailyDen) DailyPlace(ref y, ref n, summary.Score);
                foreach (var feat in summary.NewFeats)
                {
                    var info = FeatCatalog.Get(feat);
                    Extra(ref y, ref n, IconId.Feats, UiColors.Gold, $"Feat: {info.Name}  +{info.RewardGold} gold");
                }

                foreach (var heirloom in summary.NewHeirlooms) Extra(ref y, ref n, IconId.Heirloom, UiColors.Magic, "Heirloom found: " + HeirloomCatalog.Get(heirloom).Name);
                foreach (var shade in summary.ShadesLaidToRest) Extra(ref y, ref n, IconId.Candle, UiColors.Parchment, $"{shade.Title} is laid to rest");
                foreach (var mode in summary.ModesUnlocked) Extra(ref y, ref n, Lexicon.ModeIcon(mode), UiColors.Magic, "Unlocked: " + ModeCatalog.Get(mode).Name);
                if (summary.CursesUnlocked) Extra(ref y, ref n, IconId.Curses, UiColors.Danger, "Den Curses unlocked");
            }
        }

        /// <summary>
        /// The pact's part of the summary: the Blight and its score multiplier,
        /// what the pact paid (bounties, its share of the gold) or cost (the
        /// gate's toll), titles and records earned, and what opened.
        /// </summary>
        private void PactExtras(ref float y, ref int n, RunEnd end, RunSummary summary)
        {
            if (summary.PactOpened) Extra(ref y, ref n, IconId.Blight, PactArt.Blight, "The Bone Colossus falls: the Pact of Damnation is open");
            else if (summary.ConditionsUnlocked.Count > 0)
            {
                int count = summary.ConditionsUnlocked.Count;
                Extra(ref y, ref n, IconId.Blight, PactArt.Blight, count == 1 ? "A new pact condition unlocked" : $"{count} new pact conditions unlocked");
            }

            if (summary.Blight <= 0) return;
            var blightColor = PactArt.BlightColor(summary.Blight);
            Extra(ref y, ref n, IconId.Blight, blightColor, $"Sworn at Blight {summary.Blight}: score ×{summary.ScoreMultiplier:0.0}");
            if (summary.Bounties.Count > 0)
            {
                int gold = 0, shards = 0;
                var names = new List<string>();
                foreach (var bounty in summary.Bounties)
                {
                    gold += bounty.Gold;
                    shards += bounty.Shards;
                    names.Add(PactArt.BossName(bounty.Boss));
                }

                BountyRow = Extra(ref y, ref n, IconId.Vault, UiColors.Gold, Loc.Format("Bounty paid for {bosses}: +{0} gold, +{1} shards", ("bosses", Loc.Join(", ", names)), ("0", gold), ("1", shards)));
                _ui.Play(UiCue.Bounty);
            }

            double bonus = PactRules.GoldBonus(summary.Blight);
            if (end.Escaped && bonus > 0 && end.GoldCarried > 0)
            {
                int share = Mathf.RoundToInt((float)(end.GoldCarried * bonus / (1 + bonus)));
                if (share > 0) Extra(ref y, ref n, IconId.Coin, PactArt.Blight, $"The pact paid about {share} of the gold carried (+{Mathf.RoundToInt((float)bonus * 100f)}%)");
            }

            if (summary.GateToll > 0) Extra(ref y, ref n, IconId.Coin, UiColors.Danger, $"The gate's toll took {summary.GateToll} gold");
            foreach (var milestone in summary.NewMilestones) Extra(ref y, ref n, IconId.Feats, UiColors.Gold, $"Title earned: {milestone.Title} (Blight {milestone.Blight})");
            foreach (var boss in summary.NewRecords) Extra(ref y, ref n, IconId.Crown, blightColor, $"Record: {PactArt.BossName(boss)} felled at Blight {summary.Blight}");
        }

        /// <summary>
        /// What the run did to the family's gear: what an escape banked and
        /// the shards its copies gave, what came back from a body, and after
        /// a fall what was lost, what stayed on the body and where, and
        /// anything worn that broke.
        /// </summary>
        private void GearLines(ref float y, ref int n, RunSummary summary, Heir heir)
        {
            var kept = new List<GearItem>();
            foreach (var grant in summary.GearBanked)
            {
                if (grant.IsNew) kept.Add(grant.Item);
            }

            string bankedLine = summary.FirstFindKept != null ? "First find, sent home: " : "Gear banked: ";
            if (kept.Count > 0) Extra(ref y, ref n, IconId.Satchel, UiColors.Gold, bankedLine + GearUi.List(GearUi.Sorted(kept, false), 2));
            if (summary.GearShards > 0)
            {
                int copies = summary.GearBanked.Count - kept.Count;
                Extra(ref y, ref n, IconId.Shard, UiColors.Magic, "+" + summary.GearShards + " shards from " + (copies == 1 ? "a copy" : copies + " copies") + " of gear you own");
            }

            foreach (var recovery in summary.GearRecovered)
            {
                string items = GearUi.List(GearUi.Sorted(recovery.Items, false), 1);
                Extra(ref y, ref n, IconId.Candle, UiColors.Parchment, recovery.LeftBehind > 0
                    ? Loc.Format("From {heir}'s body: {items}, {0} left behind", ("heir", recovery.Fallen.Name), ("items", items), ("0", recovery.LeftBehind))
                    : Loc.Format("From {heir}'s body: {items}", ("heir", recovery.Fallen.Name), ("items", items)));
            }

            if (summary.GearLost.Count > 0) Extra(ref y, ref n, IconId.Satchel, UiColors.Danger, "Gear lost in the den: " + GearUi.List(GearUi.Sorted(summary.GearLost, false), 2));
            if (summary.GearLeftEquipped.Count > 0)
            {
                Extra(ref y, ref n, IconId.Armory, UiColors.Danger, "Worn gear that fell too: " + GearUi.List(GearUi.Sorted(summary.GearLeftEquipped, false), summary.GearLeftEquipped.Count > 2 ? 1 : 2));
            }

            if (summary.GearBody != null && summary.GearBody.Count > 0)
            {
                var body = summary.GearBody;
                var fallen = heir != null && heir.Id == body.HeirId ? heir : summary.Heir;
                BodyRow = Extra(ref y, ref n, IconId.Skull, UiColors.Magic, Loc.Format("{items} left on {place}", ("items", GearUi.BestAndMore(body.Items)), ("place", GearUi.BodyPlace(fallen, body.Floor))));
            }

            if (summary.GearBroke.Count > 0)
            {
                int broke = summary.GearBroke.Count;
                BrokeRow = Extra(ref y, ref n, IconId.GearHammer, UiColors.Danger,
                    Loc.Format(broke == 1 ? "Broke: {items}. Mend it in the Armory" : "Broke: {items}. Mend them in the Armory",
                        ("items", GearUi.List(GearUi.Sorted(summary.GearBroke, false), broke > 2 ? 1 : 2))));
            }
        }

        /// <summary>Whom of the house this run was about, and the torn page it turned up. The page never falls off a full plate.</summary>
        private void StoryLines(ref float y, ref int n, RunSummary summary)
        {
            if (summary.Echo != null && n < MaxExtras - (summary.Page != null ? 1 : 0)) Extra(ref y, ref n, IconId.Candle, UiColors.Parchment, summary.Echo);
            if (summary.Page == null) return;
            var page = summary.Page;
            PageRow = Extra(ref y, ref n, IconId.Scroll, UiColors.Gold, "On the stairs: a torn page");
            if (PageRow != null) LedgerSheet.Offer(_ui, PageRow, () => ReadPage(page));
        }

        /// <summary>Holds the page up.</summary>
        public void ReadPage(LedgerPage page)
        {
            if (PageSheet == null)
            {
                PageSheet = LedgerSheet.Create(_ui, _root);
                PageSheet.Closed += () => Reading?.Invoke(null);
            }

            PageSheet.Show(page);
            Reading?.Invoke(page);
        }

        /// <summary>The den events line of the last summary shown, or null when the run met none.</summary>
        public string EventsLine { get; private set; }

        /// <summary>"3 den events: +45 gold", "1 den event: 20 gold lost", or null for a run that met none.</summary>
        /// <summary>The summary's line for a continued descent: "Resumed once", "Resumed 3 times".</summary>
        public static string ResumedText(int resumes) => resumes == 1 ? "Resumed once" : $"Resumed {resumes} times";

        public static string EventsText(RunEnd end)
        {
            if (end.Events <= 0) return null;
            string met = end.Events == 1 ? "1 den event" : end.Events + " den events";
            if (end.EventGold > 0) return met + ": +" + end.EventGold + " gold";
            if (end.EventGold < 0) return met + ": " + -end.EventGold + " gold lost";
            return met + ", no gold either way";
        }

        /// <summary>Where this Daily Den run lands among today's rival houses.</summary>
        private void DailyPlace(ref float y, ref int n, int score)
        {
            var rivals = DailyBoardView.Rivals(_family != null ? _family.Live.Today : DailyDen.Today(null));
            var board = DailyBoard.With(rivals, "You", score, true);
            int place = DailyBoard.PlaceOfPlayer(board);
            Extra(ref y, ref n, IconId.Feats, place <= 3 ? UiColors.Gold : UiColors.Ivory,
                place == 1 ? "First on today's board: no rival house banked more" : $"Place {place} of {board.Count} on today's board");
        }

        private RectTransform Extra(ref float y, ref int n, IconId icon, Color tint, string text)
        {
            if (n >= MaxExtras) return null;
            var row = UiKit.Rect(_extras, "Extra", new Vector2(0.5f, 1f), Vector2.zero, new Vector2(940, 68));
            var group = row.gameObject.AddComponent<CanvasGroup>();
            _ui.Chrome.Medallion(row, "Icon", new Vector2(0, 0.5f), new Vector2(34, 0), 60, icon, Color.Lerp(tint, Color.black, 0.65f), tint);
            var label = _ui.Type.Text(row, "Text", text, TextStyle.BodyStrong, new Vector2(0, 0.5f), new Vector2(84 + 426, 0), new Vector2(852, 60), TextAlignmentOptions.Left);
            label.fontSize = 32;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.color = Color.Lerp(tint, Color.white, 0.6f);

            // A long line (three gear names, German) takes a second line while the plate has room for it, then an ellipsis.
            float height = 68f;
            bool wraps = TextPipe.Preferred(label, text, 4000f, 60f).x > 848f;
            if (wraps) label.fontSize = UiSpace.MinText;
            if (wraps && _spare >= WrapStep)
            {
                _spare -= WrapStep;
                height += WrapStep;
                label.rectTransform.sizeDelta = new Vector2(852, height);
                label.lineSpacing = -12f;
            }
            else label.textWrappingMode = TextWrappingModes.NoWrap;

            row.sizeDelta = new Vector2(940, height);
            var spot = new Vector2(0, -y - RowStep * 0.5f - (height - 68f) * 0.5f);
            row.anchoredPosition = spot;
            Motion.Fade(group, 0f, 1f, 0.25f, Ease.OutCubic, FirstLine + n * 0.09f);
            Motion.Move(row, spot + new Vector2(-40, 0), spot, 0.3f, Ease.OutCubic, FirstLine + n * 0.09f);
            _extraRows.Add(row.gameObject);
            _extraGroups.Add(group);
            _extraSpots.Add(spot);
            _extraTexts.Add(text);
            y += RowStep + height - 68f;
            n++;
            _extrasPlate.sizeDelta = new Vector2(1000, y + 24f);
            return row;
        }
    }
}
