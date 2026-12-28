using System;
using GaliosDen.Core.Locale;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// What lies over the picture while a scene plays (unity/DESIGN.md,
    /// "Scenes"): two black bars, one line of text in the lower one with the
    /// name of whoever says it over it, the family's names as small lights, and the game's title when a scene ends on
    /// it. A tap or a key asks for the next line, holding or the Back button
    /// leaves. It only draws and listens; what plays, and for how long, is
    /// the scene player's (<see cref="Flow.ScenePlayer"/>). A line never moves
    /// once it is there, and is broken into at most two lines of about the same
    /// length. Unscaled time, and nothing is built or allocated per frame.
    /// </summary>
    public sealed class SceneView : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        /// <summary>Seconds a finger, mouse button or key is held to leave.</summary>
        public const float HoldToLeave = 0.85f;

        /// <summary>A touch shorter than this is a tap; the hold line starts to fill after it.</summary>
        public const float TapWithin = 0.28f;

        /// <summary>The bars, of the 1920 units a tall screen has at least. The lower one holds three lines of text.</summary>
        public const float LowerBar = 356f;
        public const float UpperBar = 176f;

        /// <summary>The largest and smallest a line is set; the largest at which it fits in two lines is taken.</summary>
        public const float LineLargest = 58f;
        public const float LineSmallest = 40f;

        private const float LineWidth = 980f;
        private const float WideLineWidth = 1500f;
        private const float WideLowerBar = 300f;
        private const float WideUpperBar = 150f;
        private const float LineFade = 0.45f;
        private const float HintSeconds = 6f;
        private const int LightPool = 128;
        private const int LabelPool = 48;

        private UiContext _ui;
        private RectTransform _root;
        private CanvasGroup _group;
        private Image _veil;
        private RectTransform _sky;
        private RectTransform _upper;
        private RectTransform _lower;
        private TextMeshProUGUI _line;
        private TextMeshProUGUI _speaker;
        private TextMeshProUGUI _hint;
        private TextMeshProUGUI _title;
        private Image _hold;
        private Image _holdBack;
        private float _bars;
        private float _lineAlpha;
        private float _lineGoal;
        private float _titleAlpha;
        private float _titleGoal;
        private float _hintAlpha;
        private float _clock;
        private float _downAt = -1f;
        private bool _keyDown;
        private bool _leaving;
        private bool _wide;

        // The names
        private readonly Image[] _lights = new Image[LightPool];
        private readonly RectTransform[] _lightRects = new RectTransform[LightPool];
        private readonly TextMeshProUGUI[] _labels = new TextMeshProUGUI[LabelPool];
        private readonly RectTransform[] _labelRects = new RectTransform[LabelPool];
        private int _lightCount;
        private int _labelCount;

        /// <summary>A tap: the next line.</summary>
        public event Action Next;

        /// <summary>A hold, or the Back button: the scene is left.</summary>
        public event Action Leave;

        public bool Open => _root != null && _root.gameObject.activeSelf;

        /// <summary>The line on screen now (empty between lines), as it was given.</summary>
        public string Line { get; private set; } = string.Empty;

        public TextMeshProUGUI LineLabel => _line;

        /// <summary>Who says the line, over it; empty for the narrator.</summary>
        public TextMeshProUGUI SpeakerLabel => _speaker;

        public TextMeshProUGUI TitleLabel => _title;

        /// <summary>Seconds since the last frame; a picture gallery steps it by hand.</summary>
        public Func<float> Delta { get; set; } = () => Time.unscaledDeltaTime;

        public TextMeshProUGUI HintLabel => _hint;

        /// <summary>How many names are on screen or have been this scene (tests read it).</summary>
        public int NamesGiven => _labelCount;

        public string NameAt(int index) => _labels[index].text;

        /// <summary>The black over the picture, under the bars and the words: 0 clear, 1 black.</summary>
        public float Veil
        {
            get => _veil.color.a;
            set
            {
                float a = Mathf.Clamp01(value);
                if (Mathf.Abs(_veil.color.a - a) > 0.0005f || (a == 0f && _veil.color.a != 0f)) _veil.color = new Color(0f, 0f, 0f, a);
            }
        }

        /// <summary>0 with the bars off the screen, 1 with them in place.</summary>
        public float Bars
        {
            get => _bars;
            set
            {
                float b = Mathf.Clamp01(value);
                if (b == _bars) return;
                _bars = b;
                PlaceBars();
            }
        }

        public static SceneView Create(UiContext ui, Transform parent)
        {
            var root = UiKit.Stretch(parent, "Scene");
            var view = root.gameObject.AddComponent<SceneView>();
            view._ui = ui;
            view._root = root;
            SafeAreaFitter.Fit(root);
            view.Build();
            root.gameObject.SetActive(false);
            BackStack.Register(root, () => view.Open && !view._leaving, view.AskLeave);
            return view;
        }

        private void Build()
        {
            _group = _root.gameObject.AddComponent<CanvasGroup>();
            var centre = new Vector2(0.5f, 0.5f);

            // The veil also takes every tap, so nothing behind a scene is touched.
            _veil = _ui.Chrome.Scrim(_root, "Veil", 0f);
            _veil.color = new Color(0, 0, 0, 0);

            _sky = SafeArea.BleedOut(UiKit.Stretch(_root, "Names"));
            UiKit.SubCanvas(_sky, false);
            for (int i = 0; i < LightPool; i++)
            {
                var rt = UiKit.Rect(_sky, "Light", centre, Vector2.zero, new Vector2(40, 40));
                _lights[i] = UiKit.Image(rt, UiArt.Glow, Color.clear);
                _lightRects[i] = rt;
                rt.gameObject.SetActive(false);
            }

            for (int i = 0; i < LabelPool; i++)
            {
                var label = _ui.Type.Text(_sky, "Name", string.Empty, TextStyle.LoreItalic, centre, Vector2.zero, new Vector2(420, 70));
                label.fontSize = 50f;
                label.color = TypeKit.Ivory;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.overflowMode = TextOverflowModes.Overflow;
                label.raycastTarget = false;
                _labels[i] = label;
                _labelRects[i] = label.rectTransform;
                label.gameObject.SetActive(false);
            }

            _title = _ui.Type.Text(_root, "Title", string.Empty, TextStyle.Title, new Vector2(0.5f, 1f), new Vector2(0, -470), new Vector2(1000, 160));
            _title.textWrappingMode = TextWrappingModes.NoWrap;
            _title.enableAutoSizing = true;
            _title.fontSizeMin = 60f;
            _title.fontSizeMax = 108f;
            _title.gameObject.SetActive(false);

            _upper = UiKit.Rect(_root, "UpperBar", new Vector2(0.5f, 1f), Vector2.zero, new Vector2(6000f, UpperBar + SafeArea.Bleed), new Vector2(0.5f, 0f));
            UiKit.Image(_upper, null, Color.black);
            _lower = UiKit.Rect(_root, "LowerBar", new Vector2(0.5f, 0f), Vector2.zero, new Vector2(6000f, LowerBar + SafeArea.Bleed), new Vector2(0.5f, 1f));
            UiKit.Image(_lower, null, Color.black);

            _line = _ui.Type.Text(_root, "Line", string.Empty, TextStyle.Lore, new Vector2(0.5f, 0f), new Vector2(0, LowerBar * 0.5f + 8f), new Vector2(960f, LowerBar - 60f));
            _line.textWrappingMode = TextWrappingModes.Normal;
            _line.enableAutoSizing = false;
            _line.fontSize = LineLargest;
            _line.lineSpacing = 2f;
            _line.color = TypeKit.Ivory;
            // A number inside a sentence is set in the sentence's own face.
            TextPipe.On(_line).Lining = false;
            TextPipe.On(_line).Tied = true;
            _speaker = _ui.Type.Text(_root, "Speaker", string.Empty, TextStyle.Caption, new Vector2(0.5f, 0f), new Vector2(0, LowerBar - 60f), new Vector2(960f, 46f));
            _speaker.fontSize = 34f;
            _speaker.characterSpacing = 6f;
            _speaker.color = UiColors.Gold;
            _speaker.textWrappingMode = TextWrappingModes.NoWrap;

            _hint = _ui.Type.Text(_root, "Hint", "Tap for the next line  ·  hold to skip", TextStyle.Caption, new Vector2(0.5f, 1f), new Vector2(0, -UpperBar * 0.5f), new Vector2(960, 44));
            _hint.fontSize = 30f;
            _hint.color = TypeKit.Faint;
            _hint.textWrappingMode = TextWrappingModes.NoWrap;
            _holdBack = UiKit.Image(UiKit.Rect(_root, "HoldBack", new Vector2(0.5f, 1f), new Vector2(0, -UpperBar * 0.5f - 34f), new Vector2(420, 5)), null, new Color(1f, 1f, 1f, 0f));
            var fill = UiKit.Rect(_root, "Hold", new Vector2(0.5f, 1f), new Vector2(0, -UpperBar * 0.5f - 34f), new Vector2(420, 5));
            _hold = UiKit.Image(fill, null, UiColors.Gold);
            fill.localScale = new Vector3(0f, 1f, 1f);
        }

        // ---------- Opening and closing ----------

        /// <summary>Puts the view up: bars in place (or off the screen, to slide in), the picture black.</summary>
        public void Show(bool barsIn)
        {
            _root.gameObject.SetActive(true);
            _group.alpha = 1f;
            _leaving = false;
            _downAt = -1f;
            _keyDown = false;
            _clock = 0f;
            _lineAlpha = _lineGoal = 0f;
            _titleAlpha = _titleGoal = 0f;
            _hintAlpha = 0f;
            Line = string.Empty;
            _line.text = string.Empty;
            _line.alpha = 0f;
            _speaker.text = string.Empty;
            _speaker.alpha = 0f;
            _hint.alpha = 0f;
            _title.gameObject.SetActive(false);
            HideNames();
            Fit(true);
            _bars = barsIn ? 1f : 0f;
            PlaceBars();
            ShowHold(0f);
        }

        /// <summary>Takes the view down at once.</summary>
        public void Hide()
        {
            if (!Open) return;
            HideNames();
            _root.gameObject.SetActive(false);
        }

        /// <summary>The whole view's strength, for the hand-over to the Hall.</summary>
        public float Alpha
        {
            get => _group.alpha;
            set => _group.alpha = value;
        }

        // ---------- Words ----------

        /// <summary>Shows a line; it fades in over the last one's place, with <paramref name="speaker"/>'s name over it. An empty line clears it.</summary>
        public void Say(string line, string speaker = null)
        {
            Line = line ?? string.Empty;
            _lineAlpha = 0f;
            _line.alpha = 0f;
            _line.text = Line;
            // The voice that tells the story is written in italics; somebody who is there speaks upright.
            _line.font = speaker == null ? _ui.Type.LoreItalic : _ui.Type.Lore;
            _speaker.text = speaker ?? string.Empty;
            _speaker.alpha = 0f;
            SetLine();
            _lineGoal = Line.Length > 0 ? 1f : 0f;
        }

        /// <summary>
        /// Sizes and breaks the line: the largest letters at which it takes two
        /// lines or fewer, and then the narrowest column that still holds it in
        /// two, so the two are about as long as each other.
        /// </summary>
        private void SetLine()
        {
            float widest = Mathf.Min(_wide ? WideLineWidth : LineWidth, Mathf.Max(400f, (_wide ? Window.x : _root.rect.width) - 60f));
            var rt = _line.rectTransform;
            float height = rt.sizeDelta.y;
            float size = LineLargest;
            for (; size > LineSmallest; size -= 2f)
            {
                _line.fontSize = size;
                if (LinesAt(widest) <= 2) break;
            }

            _line.fontSize = size;
            int lines = LinesAt(widest);
            float width = widest;
            while (lines > 1 && width > widest * 0.5f && LinesAt(width - 30f) <= lines) width -= 30f;
            rt.sizeDelta = new Vector2(width, height);
        }

        private int LinesAt(float width)
        {
            float one = _line.fontSize * 1.05f;
            return Mathf.Max(1, Mathf.RoundToInt(TextPipe.Preferred(_line, Line, width, 4000f).y / (one * 1.2f)));
        }

        /// <summary>Lets the line fade away before the next one.</summary>
        public void Quiet() => _lineGoal = 0f;

        /// <summary>The game's name in gold, written letter by letter over the picture.</summary>
        public void ShowTitle(string title)
        {
            Line = title ?? string.Empty;
            _lineGoal = 0f;
            _title.gameObject.SetActive(true);
            _title.text = Line.ToUpperInvariant();
            _title.alpha = 1f;
            _titleAlpha = _titleGoal = 1f;
            MagicText.On(_title).SpellIn(0.09f, true, 8f, 0.6f);
        }

        public void FadeTitle() => _titleGoal = 0f;

        // ---------- The names ----------

        /// <summary>Readies one light for each name (and <paramref name="extra"/> without one); all of them dark until <see cref="Light"/>.</summary>
        public void PrepareNames(string[] names, int extra)
        {
            HideNames();
            _labelCount = Mathf.Min(names.Length, LabelPool);
            _lightCount = Mathf.Min(_labelCount + Mathf.Max(0, extra), LightPool);
            for (int i = 0; i < _lightCount; i++)
            {
                _lights[i].color = Color.clear;
                _lightRects[i].gameObject.SetActive(true);
            }

            for (int i = 0; i < _labelCount; i++)
            {
                TextPipe.Keep(_labels[i]);
                _labels[i].text = names[i];
                _labels[i].alpha = 0f;
                _labels[i].gameObject.SetActive(true);
            }
        }

        /// <summary>The lights readied by the last <see cref="PrepareNames"/>.</summary>
        public int LightCount => _lightCount;

        /// <summary>
        /// Places one light: <paramref name="at"/> in the camera's viewport
        /// (0 to 1 each way), its size in units, how strong it is, and how
        /// strongly its name shows beside it.
        /// </summary>
        public void Light(int index, Vector2 at, float size, Color color, float name)
        {
            if (index < 0 || index >= _lightCount) return;
            var area = _sky.rect;
            // The names' layer bleeds past the safe area; the viewport is the whole screen.
            var screen = ScreenRect(area);
            var p = new Vector2(Mathf.Lerp(screen.xMin, screen.xMax, at.x), Mathf.Lerp(screen.yMin, screen.yMax, at.y));
            _lightRects[index].anchoredPosition = p;
            _lightRects[index].sizeDelta = new Vector2(size, size);
            _lights[index].color = color;
            if (index >= _labelCount) return;
            float width = screen.width * 0.5f - 24f;
            // A long name near the edge is kept whole.
            float half = _labels[index].preferredWidth * 0.5f;
            _labelRects[index].anchoredPosition = new Vector2(Mathf.Clamp(p.x, screen.center.x - width + half, screen.center.x + width - half), p.y + 44f);
            _labels[index].canvasRenderer.SetAlpha(name);
            if (_labels[index].alpha != 1f) _labels[index].alpha = 1f;
        }

        /// <summary>The whole screen in the names layer's own units, whatever the safe area cuts off.</summary>
        private Rect ScreenRect(Rect area)
        {
            var safe = SafeArea.Read(out var size);
            if (_root.rect.width <= 0f || safe.width <= 0f) return area;
            var canvas = _line.canvas != null ? _line.canvas.rootCanvas : null;
            if (canvas == null) return area;
            var whole = ((RectTransform)canvas.transform).rect;
            var middle = _sky.InverseTransformPoint(canvas.transform.TransformPoint(whole.center));
            return new Rect(middle.x - whole.width * 0.5f, middle.y - whole.height * 0.5f, whole.width, whole.height);
        }

        private void HideNames()
        {
            for (int i = 0; i < _lightCount; i++) _lightRects[i].gameObject.SetActive(false);
            for (int i = 0; i < _labelCount; i++) _labels[i].gameObject.SetActive(false);
            _lightCount = 0;
            _labelCount = 0;
        }

        // ---------- Frame ----------

        private void Update()
        {
            float dt = Mathf.Min(Delta(), 0.1f);
            _clock += dt;
            Fit(false);
            float line = Mathf.MoveTowards(_lineAlpha, _lineGoal, dt / LineFade);
            if (line != _lineAlpha)
            {
                _lineAlpha = line;
                _line.alpha = _speaker.alpha = line * line * (3f - 2f * line);
            }

            if (_title.gameObject.activeSelf)
            {
                float title = Mathf.MoveTowards(_titleAlpha, _titleGoal, dt / 0.6f);
                if (title != _titleAlpha)
                {
                    _titleAlpha = title;
                    _title.alpha = title;
                    if (title <= 0f) _title.gameObject.SetActive(false);
                }
            }

            // The hint waits until the first line has been read, and leaves the picture alone after a while.
            float hint = _clock > 2.2f && _clock < 2.2f + HintSeconds && _bars > 0.9f ? 1f : 0f;
            if (_downAt >= 0f) hint = 1f;
            float shown = Mathf.MoveTowards(_hintAlpha, hint, dt / 0.5f);
            if (shown != _hintAlpha)
            {
                _hintAlpha = shown;
                _hint.alpha = shown * 0.85f;
            }

            Keys();
            if (_downAt < 0f || _leaving) return;
            float held = Time.unscaledTime - _downAt;
            ShowHold(Mathf.InverseLerp(TapWithin, HoldToLeave, held));
            if (held >= HoldToLeave) AskLeave();
        }

        private void Keys()
        {
            bool down = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.KeypadEnter);
            if (down == _keyDown) return;
            _keyDown = down;
            if (down) Press();
            else Release();
        }

        private void ShowHold(float share)
        {
            _hold.rectTransform.localScale = new Vector3(Mathf.Clamp01(share), 1f, 1f);
            _holdBack.color = new Color(1f, 1f, 1f, share > 0f ? 0.16f : 0f);
        }

        /// <summary>
        /// The whole window in canvas units. The view's own root is only the column a phone would show,
        /// also in a wide window, so the scene's shape is never read from it.
        /// </summary>
        private Vector2 Window
        {
            get
            {
                var canvas = _line.canvas != null ? _line.canvas.rootCanvas : null;
                return canvas != null ? ((RectTransform)canvas.transform).rect.size : _root.rect.size;
            }
        }

        private void Fit(bool force)
        {
            var size = Window;
            bool wide = size.x > size.y;
            if (!force && wide == _wide) return;
            _wide = wide;
            float lower = wide ? WideLowerBar : LowerBar;
            float upper = wide ? WideUpperBar : UpperBar;
            _line.rectTransform.sizeDelta = new Vector2(wide ? WideLineWidth : LineWidth, lower - 90f);
            _line.rectTransform.anchoredPosition = new Vector2(0, lower * 0.5f - 12f);
            _speaker.rectTransform.anchoredPosition = new Vector2(0, lower - 54f);
            if (Line.Length > 0) SetLine();
            // A wide window is measured by its height, so its small print is set larger: 16 px or more in a 1440x900 window.
            _speaker.fontSize = wide ? 44f : 34f;
            _hint.fontSize = wide ? 42f : 30f;
            _hint.rectTransform.anchoredPosition = new Vector2(0, -upper * 0.5f);
            _hold.rectTransform.anchoredPosition = _holdBack.rectTransform.anchoredPosition = new Vector2(0, -upper * 0.5f - 34f);
            _title.rectTransform.anchoredPosition = new Vector2(0, wide ? -330f : -470f);
            PlaceBars();
        }

        private void PlaceBars()
        {
            float ease = _bars * _bars * (3f - 2f * _bars);
            // Off the screen at 0, whatever the safe area leaves outside the root.
            _upper.anchoredPosition = new Vector2(0, -(_wide ? WideUpperBar : UpperBar) * ease + (1f - ease) * SafeArea.Bleed);
            _lower.anchoredPosition = new Vector2(0, (_wide ? WideLowerBar : LowerBar) * ease - (1f - ease) * SafeArea.Bleed);
        }

        // ---------- Touch ----------

        public void OnPointerDown(PointerEventData eventData) => Press();

        public void OnPointerUp(PointerEventData eventData) => Release();

        private void Press()
        {
            if (_leaving) return;
            _downAt = Time.unscaledTime;
        }

        private void Release()
        {
            if (_downAt < 0f) return;
            bool tap = Time.unscaledTime - _downAt <= TapWithin;
            _downAt = -1f;
            ShowHold(0f);
            if (tap && !_leaving) Next?.Invoke();
        }

        /// <summary>Leaves, as holding does (the Back button).</summary>
        public void AskLeave()
        {
            if (!Open || _leaving) return;
            _leaving = true;
            _downAt = -1f;
            ShowHold(0f);
            _ui.Play(UiCue.Click);
            Leave?.Invoke();
        }
    }
}
