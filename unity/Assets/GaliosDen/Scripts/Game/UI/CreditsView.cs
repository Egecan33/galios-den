using System;
using System.Collections.Generic;
using GaliosDen.Core.Meta;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The credits: a slow upward roll over the 3D Hall (the director drifts the
    /// camera from <see cref="Rolled"/>), with a soft vignette, embers rising
    /// and each section's title writing itself in as it comes into view. The
    /// words come from <see cref="Credits.Build"/>; this class only sets them in
    /// type. The roll takes about <see cref="BaseSeconds"/> at normal speed (the
    /// song is not tied to it) and a long family page lengthens it instead
    /// of letting a line leave the screen in under <see cref="MinOnScreen"/> seconds. Touch, mouse button or Space held hurries it,
    /// two quick taps or the Back button leave, Escape too. With Reduced Motion
    /// it is calm pages that fade in and out instead of a roll, with no embers.
    /// Everything is built when it is shown; per frame it only moves rects and
    /// sets colours, so nothing allocates while it rolls. It runs on unscaled
    /// time and takes every tap, so the Hall behind it does not.
    /// </summary>
    public sealed class CreditsView : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        /// <summary>
        /// Seconds a roll takes at normal speed, whatever its length (the owner found 3.5 minutes too slow). The
        /// credits song is not tied to it: it plays once to its own end, after the roll or without it.
        /// </summary>
        public const float BaseSeconds = 68f;

        /// <summary>Seconds every line stays on screen at the least: a family page long enough to need it lengthens the roll.</summary>
        public const float MinOnScreen = 4.5f;

        /// <summary>The roll's length before December 2026: the credits track's length, or longer at 62 units a second (reports compare against it).</summary>
        public const float OldBaseSeconds = 214f, OldMaxSpeed = 62f;

        /// <summary>How much faster a held touch, mouse button or Space rolls.</summary>
        public const float HoldSpeed = 4f;

        /// <summary>Seconds the last page stays before the credits close themselves.</summary>
        public const float EndHold = 5f;

        private const float Width = 1080f;
        private const float TextWidth = 900f;
        private const float SectionGap = 230f;
        private const float EdgeShade = 400f;
        private const float DoubleTap = 0.45f;
        private const float HoldAfter = 0.22f;
        private const int Embers = 26;

        private static readonly Color Dim = new Color(0.02f, 0.01f, 0.04f, 0.5f);

        private UiContext _ui;
        private RectTransform _root;
        private CanvasGroup _group;
        private RectTransform _viewport;
        private RectTransform _content;
        private RectTransform _pages;
        private RectTransform _embers;
        private TextMeshProUGUI _notices;
        private TextMeshProUGUI _hint;
        private CanvasGroup _noticeGroup;
        private CanvasGroup _hintGroup;
        private CanvasGroup _keyHint;

        // The roll
        private readonly List<Heading> _headings = new List<Heading>();
        private float _thanksCentre;
        private float _contentHeight;
        private float _progress;
        private float _boost = 1f;
        private float _endClock;
        private float _shown;

        // Pages (Reduced Motion)
        private readonly List<CanvasGroup> _pageGroups = new List<CanvasGroup>();
        private readonly List<float> _pageHold = new List<float>();
        private int _page;
        private float _pageClock;

        // Touch
        private bool _down;
        private float _downAt;
        private float _lastTap = -10f;

        // Leaving
        private bool _closing;
        private float _closeClock;

        // Embers
        private readonly RectTransform[] _emberRects = new RectTransform[Embers];
        private readonly Image[] _emberImages = new Image[Embers];
        private readonly float[] _emberX = new float[Embers];
        private readonly float[] _emberY = new float[Embers];
        private readonly float[] _emberSpeed = new float[Embers];
        private readonly float[] _emberPhase = new float[Embers];

        /// <summary>Seconds between a title starting to write in and its section's lines appearing.</summary>
        private const float LinesAfterTitle = 0.35f;

        private struct Heading
        {
            public TextMeshProUGUI Label;
            public float Y;
            public bool Written;

            /// <summary>The section's lines under the title: hidden until it is written, so "A GAME BY" never shows before the game's name.</summary>
            public List<TMP_Text> Lines;
            public float WrittenAt;
            public bool LinesShown;
        }

        /// <summary>Raised each frame the roll moves, with how far through it is (0 to 1): the director drifts the camera by it.</summary>
        public event Action<float> Rolled;

        /// <summary>Raised once the credits have faded away.</summary>
        public event Action Closed;

        /// <summary>True from <see cref="Show"/> until the credits have faded away after <see cref="Close"/>.</summary>
        public bool Open => _root != null && _root.gameObject.activeSelf;

        public CreditsKind Kind { get; private set; }

        /// <summary>How far through the roll (or the pages) it is, 0 to 1.</summary>
        public float Progress => _progress;

        /// <summary>True when Reduced Motion replaced the roll with pages.</summary>
        public bool Paged { get; private set; }

        /// <summary>Multiplies the clock of the roll and the pages (not the fades); tests set it to see the end without waiting for it.</summary>
        public float SpeedUp { get; set; } = 1f;

        /// <summary>Seconds the whole roll takes at normal speed, for the content as built.</summary>
        public float Seconds { get; private set; }

        public static CreditsView Create(UiContext ui, Transform parent)
        {
            var root = UiKit.Stretch(parent, "Credits");
            SafeAreaFitter.FitColumn(root);
            var view = root.gameObject.AddComponent<CreditsView>();
            view._ui = ui;
            view._root = root;
            view.Build();
            root.gameObject.SetActive(false);
            BackStack.Register(root, () => view.Open, () => view.Close());
            return view;
        }

        private void Build()
        {
            _group = _root.gameObject.AddComponent<CanvasGroup>();

            // The dim also takes every tap, so nothing behind the credits is touched.
            var dim = _ui.Chrome.Scrim(_root, "Dim", 0f);
            dim.color = Dim;

            _embers = WindowCover.Over(UiKit.Stretch(_root, "Embers"));
            UiKit.SubCanvas(_embers, false);
            for (int i = 0; i < Embers; i++)
            {
                var rt = UiKit.Rect(_embers, "Ember", new Vector2(0f, 0f), Vector2.zero, new Vector2(12, 12));
                var image = rt.gameObject.AddComponent<Image>();
                image.sprite = UiArt.Spark;
                image.raycastTarget = false;
                _emberRects[i] = rt;
                _emberImages[i] = image;
            }

            _viewport = UiKit.Stretch(_root, "Viewport");
            _viewport.gameObject.AddComponent<RectMask2D>();
            _content = UiKit.Rect(_viewport, "Content", new Vector2(0.5f, 1f), Vector2.zero, new Vector2(Width, 100), new Vector2(0.5f, 1f));
            UiKit.SubCanvas(_content, false);
            _pages = UiKit.Stretch(_viewport, "Pages");

            var top = _ui.Chrome.Sprite(_root, "TopShade", UiArt.Fade, new Vector2(0.5f, 1f), new Vector2(0, -EdgeShade * 0.5f), new Vector2(SafeArea.Across, EdgeShade), new Color(0.02f, 0.01f, 0.04f, 0.92f));
            top.rectTransform.localScale = new Vector3(1, -1, 1);
            _ui.Chrome.Sprite(_root, "BottomShade", UiArt.Fade, new Vector2(0.5f, 0f), new Vector2(0, EdgeShade * 0.5f + 40f), new Vector2(SafeArea.Across, EdgeShade + 80f), new Color(0.02f, 0.01f, 0.04f, 0.92f));
            var vignette = UiKit.Image(WindowCover.Over(UiKit.Stretch(_root, "Vignette")), SpriteFactory.Vignette, new Color(0, 0, 0, 0.5f));
            vignette.preserveAspect = false;

            _notices = _ui.Type.Text(_root, "Notices", string.Empty, TextStyle.Caption, new Vector2(0.5f, 0f), new Vector2(0, 175), new Vector2(940, 120));
            _notices.fontSize = 24;
            _notices.color = TypeKit.Faint;
            _noticeGroup = _notices.gameObject.AddComponent<CanvasGroup>();
            _noticeGroup.alpha = 0f;

            _hint = _ui.Type.Text(_root, "Hint", "Hold to hurry  ·  tap twice to leave", TextStyle.Caption, new Vector2(0.5f, 0f), new Vector2(0, 70), new Vector2(940, 44));
            _hint.fontSize = 24;
            _hint.color = TypeKit.Faint;
            _hintGroup = _hint.gameObject.AddComponent<CanvasGroup>();
            _keyHint = KeyLine.Create(_ui, _root, "KeyHint", new Vector2(0.5f, 0f), new Vector2(0, 70), 50f, _hint.gameObject,
                (GaliosDen.Game.Challenges.KeySign.Tap, "Hurry"), (GaliosDen.Game.Challenges.KeySign.Back, "Leave")).gameObject.AddComponent<CanvasGroup>();

            _ui.Chrome.Button(_root, "Back", string.Empty, new Vector2(1f, 1f), new Vector2(-96, -110), new Vector2(124, 124), ButtonKind.Quiet, Close, IconId.Close);
        }

        // ---------- Showing ----------

        /// <summary>Builds this family's credits and starts them. Does nothing while they are already up.</summary>
        public void Show(Progression family, CreditsKind kind, string songTitle = null)
        {
            if (Open || family == null) return;
            Kind = kind;
            Paged = family.ReducedMotion;
            var sections = Credits.Build(family, kind, songTitle);
            // Active first: text only measures itself once it is awake.
            _group.alpha = 0f;
            _root.gameObject.SetActive(true);
            Clear();
            if (Paged) BuildPages(sections);
            else BuildRoll(sections);

            _progress = 0f;
            _boost = 1f;
            _endClock = 0f;
            _page = 0;
            _pageClock = 0f;
            _down = false;
            _closing = false;
            _lastTap = -10f;
            _shown = Time.unscaledTime;
            _hintGroup.alpha = 1f;
            _noticeGroup.alpha = 0f;
            SeedEmbers();
            _embers.gameObject.SetActive(!Paged);
            Apply();
        }

        /// <summary>Leaves: the credits fade away, then <see cref="Closed"/> is raised. The music is not touched.</summary>
        public void Close()
        {
            if (!Open || _closing) return;
            _closing = true;
            _closeClock = 0f;
            _ui.Play(UiCue.Click);
        }

        private void Clear()
        {
            _headings.Clear();
            _pageGroups.Clear();
            _pageHold.Clear();
            for (int i = _content.childCount - 1; i >= 0; i--) Destroy(_content.GetChild(i).gameObject);
            for (int i = _pages.childCount - 1; i >= 0; i--) Destroy(_pages.GetChild(i).gameObject);
        }

        // ---------- Building the roll ----------

        private void BuildRoll(IReadOnlyList<CreditsSection> sections)
        {
            float y = 120f;
            _thanksCentre = 0f;
            string notices = null;
            foreach (var section in sections)
            {
                if (section.Kind == CreditsSectionKind.Notices)
                {
                    notices = string.Join("\n", Texts(section));
                    continue;
                }

                float start = y;
                y = Lay(_content, section, 0, section.Lines.Count, y, true);
                if (section.Kind == CreditsSectionKind.Thanks) _thanksCentre = (start + y) * 0.5f;
                y += SectionGap;
            }

            if (_thanksCentre <= 0f) _thanksCentre = y;
            _contentHeight = y;
            _content.sizeDelta = new Vector2(Width, y);
            _notices.text = notices ?? string.Empty;
            Seconds = RollSeconds(ViewHeight());
        }

        private static IEnumerable<string> Texts(CreditsSection section)
        {
            foreach (var line in section.Lines) yield return line.Text;
        }

        /// <summary>
        /// Lays one section's lines (from..to) down from <paramref name="y"/>
        /// (distance from the top of <paramref name="parent"/>) and returns the
        /// distance below its last line. A title, when asked for, goes first and
        /// is kept hidden until it is written in.
        /// </summary>
        private float Lay(RectTransform parent, CreditsSection section, int from, int to, float y, bool withTitle)
        {
            var kind = section.Kind;
            int heading = -1;
            if (withTitle && section.Title.Length > 0)
            {
                bool banner = kind == CreditsSectionKind.Opening;
                string text = banner || kind == CreditsSectionKind.House ? section.Title.ToUpperInvariant() : section.Title;
                var title = Text(parent, "Title", text, banner ? TextStyle.Banner : TextStyle.Heading, y, TextWidth + 100f, gold: true);
                float height = Height(title, TextWidth + 100f);
                title.rectTransform.sizeDelta = new Vector2(TextWidth + 100f, height);
                title.rectTransform.anchoredPosition = new Vector2(0, -(y + height * 0.5f));
                _headings.Add(new Heading { Label = title, Y = y });
                title.enabled = false;
                y += height + 36f;
                var rule = _ui.Chrome.Divider(parent, new Vector2(0.5f, 1f), new Vector2(0, -(y + 15f)), 560f, 0.55f);
                rule.name = "Rule";
                y += 70f;
                heading = _headings.Count - 1;
            }

            int firstLine = parent.childCount;

            for (int i = from; i < to; i++)
            {
                var line = section.Lines[i];
                switch (kind)
                {
                    case CreditsSectionKind.Heirs:
                        y = Name(parent, line.Text, y, TextStyle.Subheading, UiColors.Ivory);
                        if (line.Caption.Length > 0) y = Caption(parent, line.Caption, y - 6f, false);
                        y += 40f;
                        break;
                    case CreditsSectionKind.Epilogue:
                        y = Name(parent, line.Text, y, TextStyle.LoreItalic, UiColors.Gold, 46f);
                        y += 26f;
                        break;
                    case CreditsSectionKind.Thanks:
                        bool last = i == section.Lines.Count - 1;
                        if (last)
                        {
                            y += 30f;
                            var name = Text(parent, "Name", line.Text.ToUpperInvariant(), TextStyle.Title, y, TextWidth + 100f, gold: true);
                            Fit(name, TextWidth + 100f);
                            float h = Height(name, TextWidth + 100f);
                            name.rectTransform.sizeDelta = new Vector2(TextWidth + 100f, h);
                            name.rectTransform.anchoredPosition = new Vector2(0, -(y + h * 0.5f));
                            MagicText.On(name).Shimmer(true, 4.2f, 1.2f);
                            y += h;
                        }
                        else
                        {
                            y = Name(parent, line.Text, y, TextStyle.Heading, UiColors.Ivory);
                        }

                        break;
                    default:
                        if (line.Caption.Length > 0) y = Caption(parent, line.Caption, y, true);
                        y = Name(parent, line.Text, y, kind == CreditsSectionKind.Opening ? TextStyle.Heading : TextStyle.Subheading,
                            kind == CreditsSectionKind.Opening ? UiColors.Gold : UiColors.Ivory);
                        y += kind == CreditsSectionKind.Roles || kind == CreditsSectionKind.Deeds ? 58f : 40f;
                        break;
                }
            }

            if (heading >= 0)
            {
                var lines = new List<TMP_Text>();
                for (int i = firstLine; i < parent.childCount; i++) lines.AddRange(parent.GetChild(i).GetComponentsInChildren<TMP_Text>(true));
                foreach (var label in lines) label.enabled = false;
                var entry = _headings[heading];
                entry.Lines = lines;
                _headings[heading] = entry;
            }

            return y;
        }

        private float Caption(RectTransform parent, string text, float y, bool label)
        {
            var caption = Text(parent, "Caption", text, label ? TextStyle.Label : TextStyle.Caption, y, TextWidth, false);
            if (!label)
            {
                caption.fontSize = 28;
                caption.color = TypeKit.Parchment;
            }

            float h = Height(caption, TextWidth);
            caption.rectTransform.sizeDelta = new Vector2(TextWidth, h);
            caption.rectTransform.anchoredPosition = new Vector2(0, -(y + h * 0.5f));
            return y + h + (label ? 8f : 0f);
        }

        private float Name(RectTransform parent, string text, float y, TextStyle style, Color color, float size = 0f)
        {
            var name = Text(parent, "Name", text, style, y, TextWidth, false);
            if (size > 0f) name.fontSize = size;
            name.color = color;
            Fit(name, TextWidth);
            float h = Height(name, TextWidth);
            name.rectTransform.sizeDelta = new Vector2(TextWidth, h);
            name.rectTransform.anchoredPosition = new Vector2(0, -(y + h * 0.5f));
            return y + h;
        }

        private TextMeshProUGUI Text(RectTransform parent, string name, string text, TextStyle style, float y, float width, bool gold)
        {
            var label = _ui.Type.Text(parent, name, text, style, new Vector2(0.5f, 1f), new Vector2(0, -y - 40f), new Vector2(width, 80f));
            if (gold) _ui.Type.Gold(label);
            return label;
        }

        /// <summary>A name that is too wide for the page shrinks to fit on one line instead of wrapping.</summary>
        private static void Fit(TextMeshProUGUI label, float width)
        {
            label.textWrappingMode = TextWrappingModes.NoWrap;
            // Preferred width runs a little under the drawn ink of a spaced title: keep 3% in hand.
            float wide = TextPipe.Preferred(label, label.text).x;
            float room = width * 0.97f;
            if (wide > room) label.fontSize = Mathf.Max(18f, label.fontSize * room / wide);
        }

        private static float Height(TextMeshProUGUI label, float width) =>
            Mathf.Ceil(TextPipe.Preferred(label, label.text, width, 0f).y) + 4f;

        // ---------- Building the pages (Reduced Motion) ----------

        private void BuildPages(IReadOnlyList<CreditsSection> sections)
        {
            string notices = null;
            float total = 0f;
            foreach (var section in sections)
            {
                if (section.Kind == CreditsSectionKind.Notices)
                {
                    notices = string.Join("\n", Texts(section));
                    continue;
                }

                int per = section.Kind == CreditsSectionKind.Heirs ? 5 : section.Kind == CreditsSectionKind.Roles ? 4 : 6;
                for (int from = 0; from < section.Lines.Count || from == 0; from += per)
                {
                    int to = Mathf.Min(section.Lines.Count, from + per);
                    var page = UiKit.Rect(_pages, "Page", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Width, 100f));
                    var group = page.gameObject.AddComponent<CanvasGroup>();
                    group.alpha = 0f;
                    float height = Lay(page, section, from, to, 0f, from == 0);
                    page.sizeDelta = new Vector2(Width, height);
                    float hold = 3.4f + 0.75f * Mathf.Max(1, to - from);
                    _pageGroups.Add(group);
                    _pageHold.Add(hold);
                    total += hold + 1.8f;
                    if (to >= section.Lines.Count) break;
                }
            }

            _headings.Clear();
            foreach (var group in _pageGroups)
            {
                foreach (var label in group.GetComponentsInChildren<TextMeshProUGUI>(true)) label.enabled = true;
            }

            _notices.text = notices ?? string.Empty;
            Seconds = total;
        }

        // ---------- Frame ----------

        private float ViewHeight()
        {
            float h = _root.rect.height;
            return h > 10f ? h : 1920f;
        }

        /// <summary>Seconds the roll takes for this view height: <see cref="BaseSeconds"/>, longer only if a line would leave the screen sooner than <see cref="MinOnScreen"/>.</summary>
        private float RollSeconds(float viewHeight)
        {
            float distance = RollDistance(viewHeight);
            // Even speed in the middle (Smooth keeps 3% for its eased ends): a line crosses the view in viewHeight / speed.
            float readable = distance / Mathf.Max(1f, viewHeight / MinOnScreen);
            return Mathf.Max(BaseSeconds, readable * 1.05f);
        }

        private float RollDistance(float viewHeight) => _thanksCentre + viewHeight * 0.5f;

        /// <summary>What the roll as built would have taken before it was sped up (the report's "before").</summary>
        public float OldSeconds => Paged ? Seconds : Mathf.Max(OldBaseSeconds, RollDistance(ViewHeight()) / OldMaxSpeed);

        /// <summary>Seconds a line stays on screen at normal speed, for the roll as built at this view.</summary>
        public float LineSeconds => Paged ? 0f : ViewHeight() / (RollDistance(ViewHeight()) / RollSeconds(ViewHeight()));

        /// <summary>True while a touch, the mouse button or Space is held long enough to hurry the roll.</summary>
        public bool Hurrying => _boost > 1.01f;

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            // A held touch or mouse button hurries the roll after a moment (a quick tap is half a double tap);
            // Space (or the pad's lower button) hurries it at once.
            bool held = (_down && Time.unscaledTime - _downAt > HoldAfter) || GaliosDen.Game.Gestures.Controls.Held(GaliosDen.Game.Gestures.Act.Strike);
            _boost = Mathf.MoveTowards(_boost, held ? HoldSpeed : 1f, dt * 9f);

            if (_closing)
            {
                _closeClock += dt;
                _group.alpha = 1f - Mathf.Clamp01(_closeClock / 0.6f);
                if (_closeClock >= 0.6f)
                {
                    _root.gameObject.SetActive(false);
                    _closing = false;
                    Closed?.Invoke();
                }

                return;
            }

            // Fade in over the first moments.
            _group.alpha = Mathf.Clamp01((Time.unscaledTime - _shown) / 0.9f);
            if (Paged) StepPages(dt * SpeedUp);
            else StepRoll(dt * SpeedUp);
            Apply();
            StepEmbers(dt);
            if (_hintGroup.alpha > 0f && Time.unscaledTime - _shown > 7f) _hintGroup.alpha = Mathf.MoveTowards(_hintGroup.alpha, 0f, dt * 0.6f);
            _keyHint.alpha = _hintGroup.alpha;
        }

        private void StepRoll(float dt)
        {
            if (_progress < 1f)
            {
                _progress = Mathf.Min(1f, _progress + dt * _boost / Mathf.Max(1f, RollSeconds(ViewHeight())));
            }
            else
            {
                _endClock += dt;
                _noticeGroup.alpha = Mathf.MoveTowards(_noticeGroup.alpha, 1f, dt * 0.7f);
                if (_endClock >= EndHold) Close();
            }
        }

        private void StepPages(float dt)
        {
            if (_pageGroups.Count == 0)
            {
                Close();
                return;
            }

            bool lastPage = _page == _pageGroups.Count - 1;
            _pageClock += dt * (_boost > 1.2f ? 3f : 1f);
            float length = _pageHold[_page] + 1.8f;
            if (!lastPage && _pageClock >= length)
            {
                _page++;
                _pageClock = 0f;
                lastPage = _page == _pageGroups.Count - 1;
                length = _pageHold[_page] + 1.8f;
            }

            for (int i = 0; i < _pageGroups.Count; i++)
            {
                if (i != _page)
                {
                    _pageGroups[i].alpha = 0f;
                    continue;
                }

                // Each page fades in and, unless it is the last, out again; the last one stays.
                float a = Mathf.Clamp01(_pageClock / 0.9f);
                if (!lastPage) a *= Mathf.Clamp01((length - _pageClock) / 0.9f);
                _pageGroups[i].alpha = a;
            }

            _progress = Mathf.Clamp01((_page + (lastPage ? 1f : Mathf.Clamp01(_pageClock / length))) / _pageGroups.Count);
            if (!lastPage || _pageClock < 1.2f) return;
            _noticeGroup.alpha = Mathf.MoveTowards(_noticeGroup.alpha, 1f, dt * 0.7f);
            _endClock += dt;
            if (_endClock >= EndHold) Close();
        }

        /// <summary>Puts the content where the progress says and writes in the titles that have come into view.</summary>
        private void Apply()
        {
            if (Paged)
            {
                Rolled?.Invoke(_progress);
                return;
            }

            float view = ViewHeight();
            float start = -view;
            float end = _thanksCentre - view * 0.5f;
            float y = Mathf.Lerp(start, end, Smooth(_progress));
            _content.anchoredPosition = new Vector2(0, y);
            for (int i = 0; i < _headings.Count; i++)
            {
                var heading = _headings[i];
                if (heading.Written)
                {
                    // The lines follow their title a beat after it starts writing in.
                    if (heading.LinesShown || Time.unscaledTime - heading.WrittenAt < LinesAfterTitle) continue;
                    heading.LinesShown = true;
                    _headings[i] = heading;
                    if (heading.Lines != null) foreach (var label in heading.Lines) label.enabled = true;
                    continue;
                }

                // Written when it has risen above the bottom fifth of the screen.
                if (y - heading.Y < -view * 0.8f) continue;
                heading.Written = true;
                heading.WrittenAt = Time.unscaledTime;
                _headings[i] = heading;
                heading.Label.enabled = true;
                MagicText.On(heading.Label).SpellIn(0.05f, true, 8f, 0.34f);
            }

            Rolled?.Invoke(_progress);
        }

        /// <summary>A hair of ease at both ends so the roll starts and rests softly, even speed in between.</summary>
        private static float Smooth(float t)
        {
            const float edge = 0.03f;
            if (t < edge) return t * t / (2f * edge) / (1f - edge);
            if (t > 1f - edge)
            {
                float u = 1f - t;
                return 1f - u * u / (2f * edge) / (1f - edge);
            }

            return (t - edge * 0.5f) / (1f - edge);
        }

        // ---------- Embers ----------

        private void SeedEmbers()
        {
            var random = new System.Random(7);
            float view = ViewHeight();
            for (int i = 0; i < Embers; i++)
            {
                _emberX[i] = (float)random.NextDouble() * Width;
                _emberY[i] = (float)random.NextDouble() * view;
                _emberSpeed[i] = 34f + (float)random.NextDouble() * 70f;
                _emberPhase[i] = (float)random.NextDouble() * 6.28f;
                float size = 8f + (float)random.NextDouble() * 14f;
                _emberRects[i].sizeDelta = new Vector2(size, size);
            }
        }

        private void StepEmbers(float dt)
        {
            if (Paged) return;
            float view = ViewHeight();
            float clock = Time.unscaledTime;
            float spread = Mathf.Max(1f, _embers.rect.width / Width);
            for (int i = 0; i < Embers; i++)
            {
                float y = _emberY[i] + _emberSpeed[i] * dt * (0.6f + 0.4f * _boost);
                if (y > view + 20f)
                {
                    y = -20f;
                    _emberX[i] = (_emberX[i] * 7.3f + 331f * (i + 1)) % Width;
                }

                _emberY[i] = y;
                float x = _emberX[i] * spread + Mathf.Sin(clock * 0.8f + _emberPhase[i]) * 26f;
                _emberRects[i].anchoredPosition = new Vector2(x, y);
                float rise = Mathf.Clamp01(y / view);
                float flicker = 0.6f + 0.4f * Mathf.Sin(clock * 3.1f + _emberPhase[i] * 2f);
                _emberImages[i].color = new Color(1f, 0.55f + 0.3f * (1f - rise), 0.2f, 0.7f * (1f - rise) * flicker);
            }
        }

        // ---------- Touch ----------

        public void OnPointerDown(PointerEventData eventData)
        {
            _down = true;
            _downAt = Time.unscaledTime;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            bool wasHeld = Time.unscaledTime - _downAt > HoldAfter;
            _down = false;
            if (wasHeld) return;
            if (Time.unscaledTime - _lastTap < DoubleTap) Close();
            _lastTap = Time.unscaledTime;
        }
    }
}
