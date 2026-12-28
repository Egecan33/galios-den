using System;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>The UI's disciplined colours: obsidian and gold for chrome, crest for the family, red only for danger, teal for magic, green only for healing.</summary>
    public static class UiColors
    {
        public static readonly Color ObsidianTop = Palette.Hex(0x2B2139);
        public static readonly Color ObsidianBottom = Palette.Hex(0x0F0B16);
        public static readonly Color ObsidianRow = Palette.Hex(0x3A2E4B);
        public static readonly Color ObsidianRowLow = Palette.Hex(0x1D1628);
        public static readonly Color Gold = Palette.Hex(0xE8C467);
        public static readonly Color GoldDeep = Palette.Hex(0xA8781F);
        public static readonly Color GoldFaint = new Color(0.91f, 0.77f, 0.4f, 0.32f);
        public static readonly Color Ivory = TypeKit.Ivory;
        public static readonly Color Parchment = TypeKit.Parchment;
        public static readonly Color Faint = TypeKit.Faint;
        public static readonly Color Danger = Palette.Hex(0xE5484D);
        public static readonly Color Heal = Palette.Hex(0x5BD68A);
        public static readonly Color Magic = Palette.Hex(0x3CCFC4);
        public static readonly Color Gift = Palette.Hex(0xF2C14E);
        public static readonly Color Burden = Palette.Hex(0xE5585D);
        public static readonly Color Quirk = Palette.Hex(0xA98BFF);
        public static readonly Color InkDark = Palette.Hex(0x2B1A07);

        /// <summary>The face of a tab, chip or option that is the chosen one, and of its neighbours.</summary>
        public static readonly Color Picked = Palette.Hex(0x4A3A22);
        public static readonly Color Unpicked = Palette.Hex(0x2C2337);

        public static readonly Color Shadow = new Color(0f, 0f, 0f, 0.6f);

        /// <summary>The light in the top of a card that has no warm colour of its own.</summary>
        public static readonly Color Sheen = new Color(0.62f, 0.47f, 0.86f, 0.2f);

        public static string HexOf(Color c) => ColorUtility.ToHtmlStringRGB(c);
    }

    /// <summary>
    /// The one spacing scale, in canvas units of the 1080 x 1920 reference. Screens
    /// take their margins, gaps and row heights from here so edges line up.
    /// </summary>
    public static class UiSpace
    {
        public const float Xs = 8f;
        public const float S = 16f;
        public const float M = 24f;
        public const float L = 40f;
        public const float Xl = 64f;

        /// <summary>The side margin of every screen.</summary>
        public const float Edge = 40f;

        /// <summary>The gap between tiles and cards that belong together.</summary>
        public const float Gap = 16f;

        /// <summary>The smallest thing a thumb is asked to hit, both ways.</summary>
        public const float Row = 122f;

        /// <summary>The smallest text a player is asked to read.</summary>
        public const float MinText = 30f;
    }

    public enum PanelStyle
    {
        /// <summary>Full depth: shadow, obsidian gradient, grain, top highlight, the carved gold frame.</summary>
        Card,

        /// <summary>A plain thin trim, a close shadow and no grain: list rows and small cards.</summary>
        Row,

        /// <summary>Lighter, translucent: HUD plates over the world.</summary>
        Glass,
    }

    public enum ButtonKind
    {
        /// <summary>Gold carved face, dark Cinzel label, crest glow behind: the one big action of a screen.</summary>
        Primary,

        /// <summary>Obsidian face with a gold trim and ivory label.</summary>
        Secondary,

        /// <summary>Face only on press: icon buttons in headers.</summary>
        Quiet,

        /// <summary>Dark red face: leaving or giving something up.</summary>
        Danger,
    }

    /// <summary>
    /// The panel and button kit. Panels are layered per DESIGN: a soft outer
    /// shadow, an obsidian fill with a vertical gradient and faint grain, a
    /// 1 px highlight along the top, a thin gold trim and ornamental corners.
    /// Buttons are carved: a bevelled face over a darker lip that disappears
    /// when the face sinks under a press.
    /// </summary>
    public sealed class Chrome
    {
        private RectTransform _toastRoot;
        private TextMeshProUGUI _toastText;
        private CanvasGroup _toastGroup;
        private float _toastUntil;

        public Chrome(TypeKit type)
        {
            Type = type;
            UiArt.Build();
        }

        public TypeKit Type { get; }

        /// <summary>The family's crest colour: primary buttons glow in it.</summary>
        public Color Crest { get; private set; } = Palette.Cape;

        private readonly List<Image> _crestGlows = new List<Image>();

        public void SetCrest(Color crest)
        {
            Crest = crest;
            for (int i = _crestGlows.Count - 1; i >= 0; i--)
            {
                if (_crestGlows[i] == null)
                {
                    _crestGlows.RemoveAt(i);
                    continue;
                }

                _crestGlows[i].color = crest.WithAlpha(_crestGlows[i].color.a);
            }
        }

        // ---------- Panels ----------

        public RectTransform Panel(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, PanelStyle style = PanelStyle.Card)
        {
            var rt = UiKit.Rect(parent, name, anchor, position, size);
            Dress(rt, style);
            return rt;
        }

        /// <summary>Adds the panel layers under an existing rect (they stretch with it).</summary>
        public void Dress(RectTransform rt, PanelStyle style)
        {
            bool glass = style == PanelStyle.Glass;
            bool row = style == PanelStyle.Row;

            // A row's shadow stays close to it (half the blur), so a list of rows keeps clean gaps.
            var shadow = Layer(rt, "Shadow", UiArt.Shadow, new Color(0, 0, 0, glass ? 0.35f : row ? 0.5f : 0.62f), row ? -23f : -46f, true);
            if (row) shadow.pixelsPerUnitMultiplier = 2f;
            var srt = shadow.rectTransform;
            var drop = new Vector2(0, row ? -5f : -12f);
            srt.offsetMin += drop;
            srt.offsetMax += drop;

            bool card = style == PanelStyle.Card;
            var fill = Layer(rt, "Fill", card ? UiArt.CardFace : row ? UiArt.RowFace : UiArt.Fill, Color.white, 0f, true);
            var gradient = fill.gameObject.AddComponent<VerticalGradient>();
            gradient.Set((row ? UiColors.ObsidianRow : UiColors.ObsidianTop).WithAlpha(glass ? 0.8f : 0.97f),
                (row ? UiColors.ObsidianRowLow : UiColors.ObsidianBottom).WithAlpha(glass ? 0.74f : 0.97f));

            if (card)
            {
                // Light falls in from the top edge and dies out a third of the way down.
                var sheen = Layer(rt, SheenName, UiArt.Sheen, UiColors.Sheen, 0f, false);
                var lrt = sheen.rectTransform;
                lrt.anchorMin = new Vector2(0, 1);
                lrt.anchorMax = new Vector2(1, 1);
                lrt.pivot = new Vector2(0.5f, 1f);
                float reach = Mathf.Clamp(rt.rect.height * 0.55f, 120f, 560f);
                lrt.offsetMin = new Vector2(12f, -reach);
                lrt.offsetMax = new Vector2(-12f, -10f);

                // The grain is its own texture and breaks the batch: big cards only.
                var grain = new GameObject("Grain", typeof(RectTransform)).AddComponent<RawImage>();
                var grt = grain.rectTransform;
                grt.SetParent(rt, false);
                Stretch(grt, 8f);
                grain.texture = UiArt.Grain;
                grain.color = new Color(1, 1, 1, 0.13f);
                grain.raycastTarget = false;
                var tiler = grain.gameObject.AddComponent<GrainTiler>();
                tiler.Refresh();
            }

            var highlight = Layer(rt, "Highlight", UiArt.Highlight, new Color(1f, 0.93f, 0.8f, glass ? 0.12f : card ? 0.42f : 0.2f), 0f, false);
            var hrt = highlight.rectTransform;
            hrt.anchorMin = new Vector2(0, 1);
            hrt.anchorMax = new Vector2(1, 1);
            hrt.pivot = new Vector2(0.5f, 1f);
            hrt.offsetMin = new Vector2(30f, -5f);
            hrt.offsetMax = new Vector2(-30f, -1f);

            // A row stands out by its own edge, so its gold line is only a hint: gold is kept for what is chosen or can be done.
            var trim = Layer(rt, "Trim", card ? UiArt.Trim : UiArt.TrimSmall, UiColors.Gold.WithAlpha(card ? 0.92f : row ? 0.26f : 0.36f), card ? 8f : 5f, true);
            LitFromAbove(trim);
        }

        /// <summary>Sets a picture into its panel: rounded corners in the panel's colour, the shade of the edge falling on it, and the gold line round it.</summary>
        public static void SetIn(RectTransform picture, Color panel)
        {
            Layer(picture, "Shade", UiArt.Well, Color.white.WithAlpha(0.85f), 0f, true);
            Layer(picture, "Mat", UiArt.Mat, panel.WithAlpha(1f), -1f, true);
            LitFromAbove(Layer(picture, "Line", UiArt.TrimSmall, UiColors.Gold.WithAlpha(0.6f), 0f, true));
        }

        private const string SheenName = "Sheen";

        /// <summary>
        /// The light a card stands in: every screen has one warm colour of its own (a forge, a
        /// candle, a hearth), and this is where it shows. Cards without one get the dusk's violet.
        /// </summary>
        public static void Warm(RectTransform card, Color light)
        {
            var sheen = card != null ? card.Find(SheenName) : null;
            if (sheen != null) sheen.GetComponent<Image>().color = light;
        }

        /// <summary>Gold catches the light at the top and falls to amber at the bottom.</summary>
        internal static void LitFromAbove(Image trim) =>
            trim.gameObject.AddComponent<VerticalGradient>().Set(Color.white, new Color(0.82f, 0.68f, 0.52f, 0.85f));

        public void Corners(RectTransform rt, float size, Color color)
        {
            Corner(rt, new Vector2(0, 1), new Vector2(1, 1), size, color);
            Corner(rt, new Vector2(1, 1), new Vector2(-1, 1), size, color);
            Corner(rt, new Vector2(0, 0), new Vector2(1, -1), size, color);
            Corner(rt, new Vector2(1, 0), new Vector2(-1, -1), size, color);
        }

        private static void Corner(RectTransform parent, Vector2 anchor, Vector2 flip, float size, Color color)
        {
            var rt = UiKit.Rect(parent, "Corner", anchor, new Vector2(flip.x * (size * 0.5f + 4f), -flip.y * (size * 0.5f + 4f)), new Vector2(size, size));
            rt.localScale = new Vector3(flip.x, flip.y, 1f);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = UiArt.Corner;
            image.color = color;
            image.raycastTarget = false;
        }

        /// <summary>A full-screen dimmer that also eats taps behind a sheet. It reaches past a safe-area root to the screen's real edges.</summary>
        public Image Scrim(Transform parent, string name, float alpha, bool blocks = true)
        {
            var rt = SafeArea.BleedOut(UiKit.Stretch(parent, name));
            var image = rt.gameObject.AddComponent<Image>();
            image.color = new Color(0.02f, 0.01f, 0.04f, alpha);
            image.raycastTarget = blocks;
            return image;
        }

        public Image Divider(Transform parent, Vector2 anchor, Vector2 position, float width, float alpha = 0.8f)
        {
            var rt = UiKit.Rect(parent, "Divider", anchor, position, new Vector2(width, 30f));
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = UiArt.Divider;
            image.type = Image.Type.Simple;
            image.color = UiColors.Gold.WithAlpha(alpha);
            image.raycastTarget = false;
            return image;
        }

        public Image Sprite(Transform parent, string name, Sprite sprite, Vector2 anchor, Vector2 position, Vector2 size, Color color, bool sliced = false)
        {
            var rt = UiKit.Rect(parent, name, anchor, position, size);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public Image Icon(Transform parent, string name, IconId icon, Vector2 anchor, Vector2 position, float size, Color color) =>
            Sprite(parent, name, UiArt.Icon(icon), anchor, position, new Vector2(size, size), color);

        // ---------- Buttons ----------

        public CarvedButton Button(Transform parent, string name, string label, Vector2 anchor, Vector2 position, Vector2 size,
            ButtonKind kind, Action onClick, IconId? icon = null)
        {
            var rt = UiKit.Rect(parent, name, anchor, position, size);
            var button = rt.gameObject.AddComponent<CarvedButton>();
            button.Build(this, kind, label, icon, onClick);
            return button;
        }

        internal void RegisterCrestGlow(Image glow)
        {
            glow.color = Crest.WithAlpha(glow.color.a);
            _crestGlows.Add(glow);
        }

        // ---------- Medallions ----------

        public Medallion Medallion(Transform parent, string name, Vector2 anchor, Vector2 position, float size, IconId icon, Color face, Color ink)
        {
            var rt = UiKit.Rect(parent, name, anchor, position, new Vector2(size, size));
            var medallion = rt.gameObject.AddComponent<Medallion>();
            medallion.Build(icon, face, ink);
            return medallion;
        }

        public Portrait Portrait(Transform parent, string name, Vector2 anchor, Vector2 position, float size)
        {
            var rt = UiKit.Rect(parent, name, anchor, position, new Vector2(size, size));
            var portrait = rt.gameObject.AddComponent<Portrait>();
            portrait.Build();
            return portrait;
        }

        // ---------- Chips ----------

        /// <summary>A pill with an icon and a short word, tinted by meaning (gift, burden, quirk, magic...).</summary>
        public RectTransform Chip(Transform parent, string name, string text, IconId icon, Color tint, Vector2 anchor, Vector2 position, float height = 56f, float width = 0f)
        {
            var rt = UiKit.Rect(parent, name, anchor, position, new Vector2(10, height));

            var bg = Sprite(rt, "Bg", UiArt.Pill, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, Color.white, true);
            Stretch(bg.rectTransform, 0f);
            bg.pixelsPerUnitMultiplier = 64f / height;

            var edge = Sprite(rt, "Edge", UiArt.TrimPill, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, Color.white, true);
            Stretch(edge.rectTransform, 0f);
            edge.pixelsPerUnitMultiplier = 64f / height;

            Icon(rt, "Icon", icon, new Vector2(0, 0.5f), new Vector2(height * 0.55f, 0), height * 0.56f, Color.white);

            var label = Type.Fill(rt, "Text", text, TextStyle.Label, new Vector4(height * 0.92f, 0, 14f, 0), TextAlignmentOptions.Left);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.fontSize = Mathf.Min(height * 0.62f, Mathf.Max(UiSpace.MinText, height * 0.46f));
            label.characterSpacing = 1f;

            SetChip(rt, text, icon, tint, width);
            return rt;
        }

        /// <summary>Re-labels and re-tints a chip made by <see cref="Chip"/> (pooled rows reuse them).</summary>
        public void SetChip(RectTransform chip, string text, IconId icon, Color tint, float width = 0f)
        {
            float height = chip.sizeDelta.y;
            var bg = chip.GetChild(0).GetComponent<Image>();
            var edge = chip.GetChild(1).GetComponent<Image>();
            var iconImage = chip.GetChild(2).GetComponent<Image>();
            var label = chip.GetChild(3).GetComponent<TextMeshProUGUI>();
            label.text = text;
            label.color = Color.Lerp(tint, Color.white, 0.55f);
            float textWidth = width > 0f ? width - height - 18f : TextPipe.Preferred(label, text, 2000f, height).x;
            chip.sizeDelta = new Vector2(textWidth + height + 22f, height);
            bg.color = Color.Lerp(tint, Color.black, 0.72f).WithAlpha(0.92f);
            edge.color = tint.WithAlpha(0.6f);
            iconImage.sprite = UiArt.Icon(icon);
            iconImage.color = Color.Lerp(tint, Color.white, 0.2f);
        }

        // ---------- Toast ----------

        /// <summary>A short line near the bottom of the screen ("Needs 300 gold"). One at a time.
        /// <paramref name="high"/> puts it above the Hall's bottom panel, clear of DESCEND.</summary>
        public void Toast(Transform canvasRoot, string text, Color? tint = null, bool high = false)
        {
            if (_toastRoot == null)
            {
                _toastRoot = Panel(canvasRoot, "Toast", new Vector2(0.5f, 0f), new Vector2(0, 360f), new Vector2(820f, 110f), PanelStyle.Row);
                _toastGroup = _toastRoot.gameObject.AddComponent<CanvasGroup>();
                _toastGroup.blocksRaycasts = false;
                _toastText = Type.Fill(_toastRoot, "Text", "", TextStyle.BodyStrong, new Vector4(30, 10, 30, 10));
                _toastRoot.gameObject.AddComponent<ToastTimer>().Bind(this);
            }

            _toastRoot.SetAsLastSibling();
            _toastRoot.gameObject.SetActive(true);
            _toastText.text = text;
            _toastText.color = tint ?? UiColors.Ivory;
            float width = Mathf.Clamp(TextPipe.Preferred(_toastText, text, 1400f, 80f).x + 90f, 360f, 980f);
            _toastRoot.sizeDelta = new Vector2(width, 110f);
            float y = high ? ToastHighY : 360f;
            Motion.Move(_toastRoot, new Vector2(0, y - 40f), new Vector2(0, y), 0.24f, Ease.OutBack);
            Motion.Fade(_toastGroup, 0f, 1f, 0.16f);
            _toastUntil = Time.unscaledTime + 2.2f;
        }

        /// <summary>Bottom-anchored height of a high toast: over the den art, above the mode chips and the heir card.</summary>
        private const float ToastHighY = 1290f;

        internal void TickToast()
        {
            if (_toastRoot == null || !_toastRoot.gameObject.activeSelf || _toastUntil <= 0f) return;
            if (Time.unscaledTime < _toastUntil) return;
            _toastUntil = 0f;
            Motion.Fade(_toastGroup, _toastGroup.alpha, 0f, 0.25f, Ease.InCubic, 0f, true);
        }

        // ---------- Helpers ----------

        private static Image Layer(RectTransform parent, string name, Sprite sprite, Color color, float inset, bool sliced)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            Stretch(rt, inset);
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static void Stretch(RectTransform rt, float inset)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }
    }

    /// <summary>Multiplies a graphic's vertex colours by a top-to-bottom gradient (works on sliced images).</summary>
    public sealed class VerticalGradient : BaseMeshEffect
    {
        [SerializeField] private Color top = Color.white;
        [SerializeField] private Color bottom = Color.white;

        public void Set(Color topColor, Color bottomColor)
        {
            top = topColor;
            bottom = bottomColor;
            if (graphic != null) graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;
            var v = new UIVertex();
            float min = float.MaxValue, max = float.MinValue;
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                min = Mathf.Min(min, v.position.y);
                max = Mathf.Max(max, v.position.y);
            }

            float span = Mathf.Max(0.001f, max - min);
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                var tint = Color.Lerp(bottom, top, (v.position.y - min) / span);
                v.color = (Color)v.color * tint;
                vh.SetUIVertex(v, i);
            }
        }
    }

    /// <summary>Keeps the grain at one texel per canvas pixel however big the panel is.</summary>
    [RequireComponent(typeof(RawImage))]
    public sealed class GrainTiler : UIBehaviour
    {
        public void Refresh()
        {
            var image = GetComponent<RawImage>();
            var size = ((RectTransform)transform).rect.size;
            image.uvRect = new Rect(0, 0, Mathf.Max(1f, size.x) / 128f, Mathf.Max(1f, size.y) / 128f);
        }

        protected override void OnRectTransformDimensionsChange() => Refresh();
    }

    internal sealed class ToastTimer : MonoBehaviour
    {
        private Chrome _chrome;

        public void Bind(Chrome chrome) => _chrome = chrome;

        private void Update() => _chrome?.TickToast();
    }

    /// <summary>
    /// A carved button. The face sinks 8 px onto its lip, falls into the shade of its
    /// own rim while the gold line round it lights up, and the whole button dips to
    /// 95% on press, then springs back; even the shortest tap is held long enough to see. Locked buttons lie flat
    /// and grey but still take the tap: they shake and say why. A chosen one
    /// (a tab, a filter, an option) wears a bright trim and a diamond.
    /// </summary>
    public sealed class CarvedButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, IPointerEnterHandler, ICanvasRaycastFilter
    {
        private const float Sink = 8f;

        /// <summary>The least time a press shows for: a quick tap on a phone is over in two frames.</summary>
        private const float ShortestPress = 0.07f;

        /// <summary>How far past its own edge a small button may catch a thumb.</summary>
        private const float MaxReach = 24f;

        /// <summary>Gold buttons at least this wide glow in the crest's colour.</summary>
        private const float GlowFrom = 260f;

        private static readonly Color LockedFace = Palette.Hex(0x37323D);
        private static readonly Color LockedInk = Palette.Hex(0xB4ACB8);

        private ButtonKind _kind;
        private Action _onClick;
        private RectTransform _face;
        private Image _faceImage;
        private Image _lip;
        private Image _glow;
        private Image _trim;
        private Image _highlight;
        private Image _shadow;
        private Image _icon;
        private Image _mark;
        private Image _well;
        private float _letGo = -1f;
        private VerticalGradient _gradient;
        private Chrome _chrome;
        private Spring _press = new Spring(0f);
        private Spring _hover = new Spring(0f);
        private bool _held;
        private bool _selected;
        private bool _wasLocked;
        private string _lockReason;
        private Color _faceColor;
        private Color _labelInk;
        private Color _iconInk;
        private float _breath;

        public TextMeshProUGUI Label { get; private set; }

        /// <summary>The label's text (tests read it without TextMesh Pro).</summary>
        public string LabelText => Label != null ? Label.text : string.Empty;

        public Button Button { get; private set; }

        public RectTransform Rect => (RectTransform)transform;

        public bool Locked => _lockReason != null;

        /// <summary>What kind of button it is: where the focus ring starts depends on it.</summary>
        public ButtonKind Kind => _kind;

        /// <summary>A bare X: it closes what it stands on.</summary>
        public bool Closes { get; private set; }

        /// <summary>True while this is the chosen one of its group (<see cref="SetSelected"/>).</summary>
        public bool Selected => _selected;

        /// <summary>Raised when a locked button is tapped, with the reason.</summary>
        public event Action<string> LockedTap;

        internal void Build(Chrome chrome, ButtonKind kind, string label, IconId? icon, Action onClick)
        {
            _chrome = chrome;
            _kind = kind;
            _onClick = onClick;
            Closes = icon == IconId.Close && string.IsNullOrEmpty(label);
            var size = Rect.sizeDelta;

            var hit = gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            hit.raycastTarget = true;
            float reachX = Mathf.Clamp((UiSpace.Row - size.x) * 0.5f, 0f, MaxReach);
            float reachY = Mathf.Clamp((UiSpace.Row - size.y) * 0.5f, 0f, MaxReach);
            hit.raycastPadding = new Vector4(-reachX, -reachY, -reachX, -reachY);
            Button = gameObject.AddComponent<Button>();
            Button.transition = Selectable.Transition.None;
            Button.targetGraphic = hit;
            var nav = Button.navigation;
            nav.mode = Navigation.Mode.None;
            Button.navigation = nav;
            Button.onClick.AddListener(Clicked);

            bool primary = kind == ButtonKind.Primary;
            if (primary && size.x >= GlowFrom)
            {
                // The one big action glows; a small gold plus in a list would only smear its row.
                _glow = chrome.Sprite(transform, "Glow", UiArt.Glow, new Vector2(0.5f, 0.5f), new Vector2(0, -4), size + new Vector2(200, 150), new Color(1, 1, 1, 0.42f));
                chrome.RegisterCrestGlow(_glow);
            }

            if (kind != ButtonKind.Quiet)
            {
                _shadow = chrome.Sprite(transform, "Shadow", UiArt.Shadow, new Vector2(0.5f, 0.5f), new Vector2(0, -12), size + new Vector2(46, 46), new Color(0, 0, 0, 0.6f), true);
                _shadow.pixelsPerUnitMultiplier = 2f;
            }

            _faceColor = primary ? Palette.Hex(0xF7C95B)
                : kind == ButtonKind.Danger ? Palette.Hex(0x8E2830)
                : kind == ButtonKind.Quiet ? new Color(1, 1, 1, 0f)
                : Palette.Hex(0x352A43);

            _lip = chrome.Sprite(transform, "Lip", UiArt.ButtonFace, new Vector2(0.5f, 0.5f), new Vector2(0, -Sink), size, Darker(_faceColor, 0.42f), true);
            _faceImage = chrome.Sprite(transform, "Face", UiArt.ButtonFace, new Vector2(0.5f, 0.5f), Vector2.zero, size, _faceColor, true);
            _face = _faceImage.rectTransform;
            _gradient = _faceImage.gameObject.AddComponent<VerticalGradient>();

            if (kind != ButtonKind.Quiet)
            {
                _trim = chrome.Sprite(_face, "Trim", UiArt.TrimSmall, new Vector2(0.5f, 0.5f), Vector2.zero, size - new Vector2(12, 12), Color.white, true);
                _highlight = chrome.Sprite(_face, "Highlight", UiArt.Highlight, new Vector2(0.5f, 1f), new Vector2(0, -4), new Vector2(size.x - 40, 4), new Color(1, 1, 1, primary ? 0.6f : 0.2f));
            }

            var ink = primary ? UiColors.InkDark : UiColors.Ivory;
            float iconSize = Mathf.Min(size.y * 0.5f, 64f);
            float textOffset = 0f;
            if (icon.HasValue)
            {
                bool iconOnly = string.IsNullOrEmpty(label);
                _icon = chrome.Icon(_face, "Icon", icon.Value, new Vector2(0.5f, 0.5f), Vector2.zero, iconOnly ? Mathf.Min(size.x, size.y) * 0.5f : iconSize, primary ? UiColors.InkDark.WithAlpha(0.95f) : UiColors.Gold);
                if (!iconOnly) textOffset = iconSize * 0.5f + 8f;
            }

            if (!string.IsNullOrEmpty(label))
            {
                var style = primary ? TextStyle.Subheading : TextStyle.Button;
                Label = chrome.Type.Text(_face, "Label", label, style, new Vector2(0.5f, 0.5f), new Vector2(textOffset, 2), new Vector2(size.x - SideRoom - textOffset * 2, size.y - 16));
                Label.color = ink;
                Label.enableAutoSizing = true;
                Label.fontSizeMax = Mathf.Max(primary ? Mathf.Min(56f, size.y * 0.4f) : Mathf.Min(40f, size.y * 0.38f), Mathf.Min(UiSpace.MinText, size.y * 0.5f));
                FitLines(label);
                if (primary) Label.characterSpacing = 3f;
                if (_icon != null) LayoutIcon();
            }

            ApplyColors();
        }

        /// <summary>What a label leaves free of the face, both sides together: less on a narrow tab.</summary>
        private float SideRoom => Mathf.Min(48f, Rect.sizeDelta.x * 0.14f);

        /// <summary>The smallest size at which a label of several words still stays on one line.</summary>
        private const float OneLineFrom = 32f;

        /// <summary>
        /// A label of several words on a tall button goes on two lines before it shrinks
        /// under the reading size; one word, or a low button, may shrink a little further.
        /// </summary>
        private void FitLines(string text)
        {
            bool lines = Rect.sizeDelta.y >= 96f && !string.IsNullOrEmpty(text) && text.IndexOf(' ') > 0;

            // One line while it fits at a good size: "SEND EDITH DOWN" stays whole.
            if (lines) lines = TextPipe.Preferred(Label, text).x * OneLineFrom / Mathf.Max(1f, Label.fontSizeMax) > Label.rectTransform.sizeDelta.x;
            Label.textWrappingMode = lines ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            Label.lineSpacing = lines ? -18f : 0f;
            Label.fontSizeMin = Mathf.Min(lines ? UiSpace.MinText : 24f, Label.fontSizeMax);
        }

        /// <summary>The icon beside the label, or null: tests check it never sits on the text.</summary>
        public RectTransform IconRect => _icon != null ? _icon.rectTransform : null;

        /// <summary>
        /// Puts the icon just left of the label's text. A label cannot measure itself
        /// while its screen is switched off (most screens are built hidden), so a
        /// hidden button lays out from an estimate and measures again when it shows.
        /// </summary>
        public void LayoutIcon()
        {
            if (Label == null) return;
            if (!_stacked) FitLines(Label.text);
            EvenOut();
            if (_icon == null || _stacked)
            {
                _layoutPending = false;
                return;
            }

            // A translated label too long to sit beside its icon even at its smallest size takes the
            // whole button and the icon steps aside, rather than the words running out of the face.
            if (_roomBeside < 0f) _roomBeside = Label.rectTransform.sizeDelta.x;
            float roomAlone = ((RectTransform)Label.rectTransform.parent).rect.width - SideRoom;
            if (Label.enableAutoSizing && roomAlone > _roomBeside && !string.IsNullOrEmpty(Label.text) && _icon.rectTransform.sizeDelta.x < roomAlone * 0.5f)
            {
                float atMax = TextPipe.Preferred(Label, Label.text).x;
                float atMin = atMax * Label.fontSizeMin / Mathf.Max(1f, Label.fontSizeMax);
                if (Label.textWrappingMode == TextWrappingModes.Normal) atMin *= 0.6f; // two lines
                bool alone = atMin > _roomBeside + 1f;
                _icon.enabled = !alone;
                Label.rectTransform.sizeDelta = new Vector2(alone ? roomAlone : _roomBeside, Label.rectTransform.sizeDelta.y);
                if (alone)
                {
                    Label.rectTransform.anchoredPosition = new Vector2(0f, 2f);
                    _layoutPending = false;
                    return;
                }
            }

            float room = Label.rectTransform.rect.width;
            float textWidth = 0f;
            if (Label.gameObject.activeInHierarchy)
            {
                Label.ForceMeshUpdate();
                textWidth = Label.preferredWidth;
                _layoutPending = false;
            }
            else
            {
                _layoutPending = true;
            }

            if (textWidth < 1f && !string.IsNullOrEmpty(Label.text))
            {
                // Not measurable yet: a caps label runs about 0.62 em a letter.
                textWidth = Label.text.Length * Label.fontSizeMax * 0.62f;
            }

            textWidth = Mathf.Min(textWidth, room);
            float iconSize = _icon.rectTransform.sizeDelta.x;
            float total = iconSize + 14f + textWidth;
            _icon.rectTransform.anchoredPosition = new Vector2(-total * 0.5f + iconSize * 0.5f, 0);
            Label.rectTransform.anchoredPosition = new Vector2(iconSize * 0.5f + 7f, 2);
        }

        /// <summary>
        /// Stands the icon above the words instead of beside them, for a row of narrow
        /// tabs: the words get the button's whole width, so they need not shrink.
        /// </summary>
        public void StackIcon(float iconSize = 44f)
        {
            if (_icon == null || Label == null) return;
            _stacked = true;
            _icon.enabled = true;
            float height = Rect.sizeDelta.y;
            float text = Mathf.Min(UiSpace.MinText, height * 0.34f);
            float line = text * 1.25f;
            float top = (height - iconSize - line) * 0.5f;
            _icon.rectTransform.sizeDelta = new Vector2(iconSize, iconSize);
            _icon.rectTransform.anchoredPosition = new Vector2(0f, height * 0.5f - top - iconSize * 0.5f);
            Label.rectTransform.sizeDelta = new Vector2(Rect.sizeDelta.x - UiSpace.M, line);
            Label.characterSpacing = 0f;
            Label.rectTransform.anchoredPosition = new Vector2(0f, -height * 0.5f + top + line * 0.5f);
            Label.textWrappingMode = TextWrappingModes.NoWrap;
            Label.fontSizeMax = text;
            Label.fontSizeMin = Mathf.Min(24f, text);
            _fullSize = text;
            LayoutIcon();
        }

        /// <summary>
        /// Makes the words of buttons that stand side by side the same size: the largest
        /// that fits them all, worked out again when the words or the language change.
        /// </summary>
        public static void SameSize(params CarvedButton[] group)
        {
            foreach (var button in group)
            {
                if (button == null || button.Label == null) continue;
                button._group = group;
                button._layoutPending = true;
            }

            foreach (var button in group)
            {
                if (button == null || button.Label == null) continue;
                button.EvenOut();
                break;
            }
        }

        private void EvenOut()
        {
            if (_group == null) return;
            float size = float.MaxValue;
            foreach (var b in _group)
            {
                if (b == null || b.Label == null || string.IsNullOrEmpty(b.Label.text)) continue;
                if (b._fullSize < 0f) b._fullSize = b.Label.fontSizeMax;
                b.Label.fontSizeMax = b._fullSize;
                float wide = TextPipe.Preferred(b.Label, b.Label.text).x;
                if (b.Label.textWrappingMode == TextWrappingModes.Normal) wide *= 0.6f; // two lines
                float room = b.Label.rectTransform.sizeDelta.x;
                float fits = wide > room ? b._fullSize * room / wide : b._fullSize;
                size = Mathf.Min(size, Mathf.Max(fits, b.Label.fontSizeMin));
            }

            foreach (var b in _group)
            {
                if (b != null && b.Label != null && b._fullSize > 0f) b.Label.fontSizeMax = Mathf.Min(size, b._fullSize);
            }
        }

        private bool _layoutPending;
        private bool _stacked;
        private float _roomBeside = -1f;
        private float _fullSize = -1f;
        private CarvedButton[] _group;

        private void OnEnable()
        {
            if (Label != null && (_icon != null || _group != null)) _layoutPending = true;
        }

        private void LateUpdate()
        {
            if (_layoutPending) LayoutIcon();
        }

        public void SetLabel(string text)
        {
            if (Label == null) return;
            Label.text = text;
            if (!_stacked) FitLines(text);
            LayoutIcon();
        }

        public void SetIcon(IconId icon)
        {
            if (_icon != null) _icon.sprite = UiArt.Icon(icon);
        }

        public void SetAction(Action onClick) => _onClick = onClick;

        /// <summary>Locks with a reason (shown on tap) or unlocks with null.</summary>
        public void SetLocked(string reason)
        {
            _lockReason = reason;
            ApplyColors();
        }

        /// <summary>
        /// Marks the chosen one of a group (a tab, a filter, an option): a warm face, a bright
        /// trim and a diamond on its lower edge, so it can be told apart without colour.
        /// </summary>
        public void SetSelected(bool selected)
        {
            _selected = selected;
            _faceColor = selected ? UiColors.Picked : UiColors.Unpicked;
            if (selected && _mark == null)
            {
                _mark = _chrome.Sprite(_face, "Mark", UiArt.Diamond, new Vector2(0.5f, 0f), new Vector2(0, 2f), new Vector2(24f, 24f), UiColors.Gold);
            }

            if (_mark != null) _mark.enabled = selected;
            ApplyColors();
        }

        public void SetFace(Color color)
        {
            _faceColor = color;
            ApplyColors();
        }

        /// <summary>The padding round a small button never takes a tap that is on another button.</summary>
        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
        {
            if (RectTransformUtility.RectangleContainsScreenPoint(Rect, screenPoint, eventCamera)) return true;
            var parent = transform.parent;
            if (parent == null) return true;
            for (int i = 0; i < parent.childCount; i++)
            {
                var other = parent.GetChild(i);
                if (other == transform || !other.gameObject.activeInHierarchy || !other.TryGetComponent<Selectable>(out _)) continue;
                if (RectTransformUtility.RectangleContainsScreenPoint((RectTransform)other, screenPoint, eventCamera)) return false;
            }

            return true;
        }

        private void ApplyColors()
        {
            if (_faceImage == null) return;
            bool locked = _lockReason != null;
            bool primary = _kind == ButtonKind.Primary;
            bool quiet = _kind == ButtonKind.Quiet;

            _faceImage.sprite = locked ? UiArt.ButtonFlat : UiArt.ButtonFace;
            _faceImage.color = FaceNow();
            _gradient.Set(Color.white, locked ? new Color(0.86f, 0.86f, 0.88f, 1f) : primary ? new Color(1f, 0.82f, 0.56f, 1f) : new Color(0.72f, 0.7f, 0.76f, 1f));
            _lip.color = Darker(_faceColor, 0.42f);
            _lip.enabled = !locked && _press.Value < 0.85f;
            _face.anchoredPosition = new Vector2(0, locked ? -Sink : -Sink * Mathf.Clamp01(_press.Value));
            if (_glow != null) _glow.enabled = !locked;
            if (_highlight != null) _highlight.enabled = !locked;
            if (_shadow != null) _shadow.enabled = !locked;
            if (_trim != null)
            {
                _trim.color = TrimNow();
            }

            // A gold button's dark ink would vanish on the grey face, so a locked one borrows
            // the grey ink and gets its own back. The other kinds keep theirs, a little dimmer.
            if (locked && !_wasLocked)
            {
                if (Label != null) _labelInk = Label.color;
                if (_icon != null) _iconInk = _icon.color;
            }

            if (locked || _wasLocked)
            {
                if (Label != null) Label.color = !locked ? _labelInk : quiet ? _labelInk.WithAlpha(0.7f) : LockedInk;
                if (_icon != null) _icon.color = !locked ? _iconInk : quiet ? _iconInk.WithAlpha(0.6f) : LockedInk.WithAlpha(0.85f);
            }

            _wasLocked = locked;
        }

        private Color TrimNow() => _lockReason != null ? LockedInk.WithAlpha(0.28f)
            : _kind == ButtonKind.Primary ? new Color(1f, 0.97f, 0.8f, 0.8f)
            : _selected ? new Color(1f, 0.88f, 0.52f, 1f)
            : UiColors.Gold.WithAlpha(0.62f);

        /// <summary>The face's colour for its state right now: locked, under a finger, under a pointer.</summary>
        private Color FaceNow()
        {
            if (_lockReason != null) return _kind == ButtonKind.Quiet ? _faceColor : Color.Lerp(LockedFace, _faceColor.WithAlpha(1f), 0.12f);
            var c = Color.Lerp(_faceColor, Color.white.WithAlpha(_faceColor.a), 0.12f * Mathf.Clamp01(_hover.Value));
            if (_kind == ButtonKind.Quiet) return c.WithAlpha(0.1f * Mathf.Clamp01(_press.Value));
            return Darker(c, 1f - 0.2f * Mathf.Clamp01(_press.Value));
        }

        private void Clicked()
        {
            if (_lockReason != null)
            {
                Motion.Shake(_face, 12f, 0.34f);
                LockedTap?.Invoke(_lockReason);
                return;
            }

            _onClick?.Invoke();
        }

        /// <summary>Invokes the click as if tapped (tests, keyboard, autopilot).</summary>
        public void Press() => Clicked();

        public void OnPointerDown(PointerEventData eventData)
        {
            _held = true;
            _press.Target = 1f;
            _letGo = Time.unscaledTime + ShortestPress;
            if (_well != null || _kind == ButtonKind.Quiet || _lockReason != null) return;
            _well = _chrome.Sprite(_face, "Well", UiArt.Well, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(1, 1, 1, 0f), true);
            Chrome.Stretch(_well.rectTransform, 0f);
            _well.transform.SetAsFirstSibling(); // on the face, under its line, its icon and its words
        }

        public void OnPointerUp(PointerEventData eventData) => _held = false;

        public void OnPointerExit(PointerEventData eventData)
        {
            _held = false;
            _hover.Target = 0f;
        }

        public void OnPointerEnter(PointerEventData eventData) => _hover.Target = 1f;

        private void OnDisable()
        {
            _held = false;
            _press.Snap(0f);
            _hover.Snap(0f);
            if (_well != null) _well.enabled = false;
            transform.localScale = Vector3.one;
            ApplyColors();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (!_held && _press.Target > 0f && Time.unscaledTime >= _letGo) _press.Target = 0f;
            if (!_press.Settled || _held)
            {
                _press.Step(dt, _press.Target > 0f ? 2200f : 760f, _press.Target > 0f ? 72f : 26f);
                float p = Mathf.Clamp(_press.Value, -0.4f, 1.2f);
                bool locked = _lockReason != null;
                if (!locked) _face.anchoredPosition = new Vector2(0, -Sink * Mathf.Clamp01(p));
                float s = 1f - 0.05f * p;
                transform.localScale = new Vector3(s, s, 1f);
                if (_well != null)
                {
                    _well.enabled = !locked && p > 0.02f;
                    _well.color = new Color(1, 1, 1, 0.62f * Mathf.Clamp01(p));
                }

                if (_trim != null && !locked) _trim.color = Color.Lerp(TrimNow(), new Color(1f, 0.93f, 0.66f, 1f), Mathf.Clamp01(p));
                _lip.enabled = !locked && p < 0.85f;
                _faceImage.color = FaceNow();
            }

            if (!_hover.Settled)
            {
                _hover.Step(dt, 300f, 30f);
                _faceImage.color = FaceNow();
            }

            if (_glow != null && _glow.enabled)
            {
                _breath += dt;

                // In small steps: a colour that changes every frame would re-batch the whole screen every frame.
                float a = Motion.Reduced ? 0.38f : 0.34f + Mathf.Round(Mathf.Sin(_breath * 2.2f) * 8f) * 0.0125f;
                var c = _glow.color;
                if (Mathf.Abs(c.a - a) > 0.004f)
                {
                    c.a = a;
                    _glow.color = c;
                }
            }
        }

        private static Color Darker(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);
    }

    /// <summary>An icon in a round medallion with a gold rim lit from above.</summary>
    public sealed class Medallion : MonoBehaviour
    {
        public Image Glow { get; private set; }
        public Image Face { get; private set; }
        public Image Icon { get; private set; }
        public Image Rim { get; private set; }

        internal void Build(IconId icon, Color face, Color ink)
        {
            var rt = (RectTransform)transform;
            float size = rt.sizeDelta.x;
            Glow = Add("Glow", UiArt.Glow, size * 1.7f, new Color(1f, 0.75f, 0.35f, 0f));
            Face = Add("Face", UiArt.MedallionFace, size, face);
            Icon = Add("Icon", UiArt.Icon(icon), size * 0.52f, ink);
            Rim = Add("Rim", UiArt.MedallionRim, size, Color.white);
        }

        public void Set(IconId icon, Color face, Color ink)
        {
            Icon.sprite = UiArt.Icon(icon);
            Face.color = face;
            Icon.color = ink;
        }

        public void SetGlow(Color color, float alpha)
        {
            Glow.color = color.WithAlpha(alpha);
        }

        private Image Add(string name, Sprite sprite, float size, Color color)
        {
            var rt = UiKit.Rect(transform, name, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }
    }

    /// <summary>
    /// An heir's face in a medallion: class colour behind, shoulders in the
    /// family crest, skin, hair and beard from their look, a class badge.
    /// </summary>
    public sealed class Portrait : MonoBehaviour
    {
        private Image _glow;
        private Image _face;
        private Image _shoulders;
        private Image _head;
        private Image _hair;
        private Image _beard;
        private Image _features;
        private Image _irises;
        private Image _fringe;
        private Image _rim;
        private Image _badgeFace;
        private Image _badgeIcon;
        private Image _badgeRim;
        private CanvasGroup _group;
        private PhotoView _photo;

        public Image Glow => _glow;

        /// <summary>The photograph of the heir over the drawn face, once one was asked for.</summary>
        public PhotoView Photo => _photo;

        /// <summary>From this size on a portrait asks for the large photograph.</summary>
        private const float LargeFrom = 150f;

        /// <summary>How much of the medallion the round picture fills: the rim lies over its edge.</summary>
        private const float FaceShare = 0.91f;

        /// <summary>
        /// Shows the real heir, photographed. The drawn face stands in until the picture is there, and again if it is lost.
        /// </summary>
        public void Photograph(Heir heir)
        {
            float size = ((RectTransform)transform).sizeDelta.x;
            if (_photo == null)
            {
                _photo = PhotoView.Create(transform, "Photo", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * FaceShare, size * FaceShare));
                _photo.transform.SetSiblingIndex(_rim.transform.GetSiblingIndex());
                _photo.Changed = ShowDrawn;
            }

            _photo.Show(PhotoSubject.Face(heir, size >= LargeFrom));
        }

        private void ShowDrawn(bool photographed)
        {
            PhotoView.Veil(_face, photographed);
            PhotoView.Veil(_shoulders, photographed);
            PhotoView.Veil(_hair, photographed);
            PhotoView.Veil(_head, photographed);
            PhotoView.Veil(_beard, photographed);
            PhotoView.Veil(_features, photographed);
            PhotoView.Veil(_irises, photographed);
            PhotoView.Veil(_fringe, photographed);
        }

        internal void Build()
        {
            float size = ((RectTransform)transform).sizeDelta.x;
            _group = gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _glow = Add(transform, "Glow", UiArt.Glow, size * 1.8f, Vector2.zero, new Color(1, 1, 1, 0));
            _face = Add(transform, "Face", UiArt.MedallionFace, size, Vector2.zero, Color.grey);
            _shoulders = Add(transform, "Shoulders", UiArt.Shoulders, size, Vector2.zero, Color.red);
            _hair = Add(transform, "HairBack", UiArt.HairLong, size, Vector2.zero, Color.black);
            _head = Add(transform, "Head", UiArt.Head, size, Vector2.zero, Color.white);
            _beard = Add(transform, "Beard", UiArt.Beard, size, Vector2.zero, Color.black);
            _features = Add(transform, "Features", UiArt.Features, size, Vector2.zero, Color.white);
            _irises = Add(transform, "Irises", UiArt.Irises, size, Vector2.zero, Color.black);
            _fringe = Add(transform, "HairFront", UiArt.HairFront, size, Vector2.zero, Color.black);
            _rim = Add(transform, "Rim", UiArt.MedallionRim, size, Vector2.zero, Color.white);
            float badge = size * 0.36f;
            var at = new Vector2(size * 0.34f, -size * 0.34f);
            _badgeFace = Add(transform, "BadgeFace", UiArt.MedallionFace, badge, at, Color.grey);
            _badgeIcon = Add(transform, "BadgeIcon", UiArt.Icon(IconId.Knight), badge * 0.56f, at, UiColors.Ivory);
            _badgeRim = Add(transform, "BadgeRim", UiArt.MedallionRim, badge, at, Color.white);
        }

        /// <summary>Paints the portrait from an heir's look, class colour and crest.</summary>
        public void Set(Color classColor, Color crest, Color skin, Color hair, Color eyes, int hairStyle, bool beard, IconId classIcon)
        {
            _face.color = Color.Lerp(classColor, Color.white, 0.12f);
            _shoulders.color = crest;
            _head.color = skin;
            _hair.color = hair;
            // The eyes are small here: a lift keeps their colour readable beside the pupil.
            _irises.color = Color.Lerp(eyes, Color.white, 0.18f);
            _hair.sprite = hairStyle <= 1 ? UiArt.HairShort : hairStyle <= 3 ? UiArt.HairLong : UiArt.HairTied;
            _beard.enabled = beard;
            _beard.color = hair;
            _fringe.color = hair;
            _badgeFace.color = Color.Lerp(classColor, Color.black, 0.2f);
            _badgeIcon.sprite = UiArt.Icon(classIcon);
        }

        public void SetBadge(bool show)
        {
            _badgeFace.enabled = show;
            _badgeIcon.enabled = show;
            _badgeRim.enabled = show;
        }

        public void SetGlow(Color color, float alpha) => _glow.color = color.WithAlpha(alpha);

        /// <summary>Dims siblings who stayed home and the shades already laid to rest.</summary>
        public void SetDim(float alpha) => _group.alpha = alpha;

        private static Image Add(Transform parent, string name, Sprite sprite, float size, Vector2 at, Color color)
        {
            var rt = UiKit.Rect(parent, name, new Vector2(0.5f, 0.5f), at, new Vector2(size, size));
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }
    }

    /// <summary>
    /// An on/off switch: a pill track with a knob that springs across. Teal
    /// when on (it is a setting, not danger or healing).
    /// </summary>
    public sealed class SwitchView : MonoBehaviour, IPointerClickHandler
    {
        private Image _track;
        private RectTransform _knob;
        private Image _mark;
        private Spring _spring = new Spring(0f);
        private bool _on;
        private Action<bool> _changed;
        private float _travel;

        public bool On => _on;

        public static SwitchView Create(Transform parent, string name, Vector2 anchor, Vector2 position, Action<bool> changed)
        {
            var rt = UiKit.Rect(parent, name, anchor, position, new Vector2(140, 76));
            var view = rt.gameObject.AddComponent<SwitchView>();
            view._changed = changed;
            FocusMark.On(rt.gameObject);
            view._track = rt.gameObject.AddComponent<Image>();
            view._track.sprite = UiArt.Pill;
            view._track.type = Image.Type.Sliced;
            view._track.pixelsPerUnitMultiplier = 64f / 76f;
            view._track.raycastTarget = true;
            view._track.raycastPadding = new Vector4(-8f, -24f, -8f, -24f);
            var edge = UiKit.Stretch(rt, "Edge").gameObject.AddComponent<Image>();
            edge.sprite = UiArt.TrimPill;
            edge.pixelsPerUnitMultiplier = 64f / 76f;
            edge.type = Image.Type.Sliced;
            edge.color = UiColors.Gold.WithAlpha(0.35f);
            edge.raycastTarget = false;
            view._knob = UiKit.Rect(rt, "Knob", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60, 60));
            var knob = view._knob.gameObject.AddComponent<Image>();
            knob.sprite = UiArt.MedallionFace;
            knob.color = UiColors.Ivory;
            knob.raycastTarget = false;
            view._mark = UiKit.Rect(view._knob, "Mark", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(36, 36)).gameObject.AddComponent<Image>();
            view._mark.sprite = UiArt.Icon(IconId.Check);
            view._mark.raycastTarget = false;
            view._travel = 32f;
            view.Set(false, true);
            return view;
        }

        public void Set(bool on, bool instant = false)
        {
            _on = on;
            _spring.Target = on ? 1f : 0f;
            if (instant) _spring.Snap(_spring.Target);
            Apply();
        }

        public void OnPointerClick(PointerEventData eventData) => Toggle();

        public void Toggle()
        {
            Set(!_on);
            _changed?.Invoke(_on);
        }

        private void Update()
        {
            if (_spring.Settled) return;
            _spring.Step(Time.unscaledDeltaTime, 500f, 26f);
            Apply();
        }

        private void Apply()
        {
            float v = _spring.Value;
            _knob.anchoredPosition = new Vector2(Mathf.Lerp(-_travel, _travel, v), 0);
            _track.color = Color.Lerp(Palette.Hex(0x2A2234), Color.Lerp(UiColors.Magic, Color.black, 0.25f), Mathf.Clamp01(v));

            // On is a tick on the knob too, not only a colour and a side.
            _mark.color = Palette.Hex(0x14504C).WithAlpha(Mathf.Clamp01(v));
        }
    }
}
