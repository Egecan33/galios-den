using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Game.Gestures;
using GaliosDen.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.Challenges
{
    /// <summary>What a drawn key says. Each has a face for the keyboard and one for the pad in hand.</summary>
    public enum KeySign
    {
        /// <summary>The tap: SPACE, or the pad's lower button.</summary>
        Tap,

        /// <summary>All four arrows, or the D-pad.</summary>
        Arrows,

        /// <summary>Left and right only.</summary>
        Sides,
        Up,
        Health,
        Rage,
        Ability,
        Trick,
        Satchel,
        Pact,
        Pause,
        Back,
        Confirm,
        TabLeft,
        TabRight,

        /// <summary>The number keys; a pad has none and shows nothing.</summary>
        Numbers,

        /// <summary>Page Up and Page Down, or the right stick.</summary>
        Scroll,
    }

    /// <summary>
    /// One key drawn as the thing the player's hand is on: an ivory key cap
    /// with its letter or arrow, or the pad's button with the letter or shape
    /// it carries. Everything that names a key uses it (the verb pill, the
    /// lesson cards, the Controls sheet), so a key looks the same everywhere.
    /// </summary>
    public sealed class KeyCap : MonoBehaviour
    {
        private static readonly Color Face = new Color(0.957f, 0.918f, 0.835f);
        private static readonly Color Lip = new Color(0.62f, 0.52f, 0.37f);
        private static readonly Color Ink = new Color(0.13f, 0.08f, 0.17f);

        private RectTransform _root;
        private CanvasGroup _group;
        private Image _lip;
        private Image _face;
        private Image _glyph;
        private TextMeshProUGUI _label;
        private float _height;

        public RectTransform Rect => _root;

        /// <summary>How wide this key is drawn; 0 when this device has no such key.</summary>
        public float Width { get; private set; }

        /// <summary>The letters on it, or empty when it wears a drawing.</summary>
        public string Letters => _label.enabled ? _label.text : string.Empty;

        public float Alpha
        {
            set => _group.alpha = value;
        }

        /// <param name="font">The interface face; the challenge views' own when null.</param>
        public static KeyCap Create(Transform parent, string name, float height, TMP_FontAsset font = null)
        {
            var root = Draw.Group(parent, name);
            var cap = root.gameObject.AddComponent<KeyCap>();
            cap._root = root;
            cap._height = height;
            cap._group = root.gameObject.AddComponent<CanvasGroup>();
            cap._group.blocksRaycasts = false;
            cap._lip = Draw.Sliced(root, "Lip", Lip, new Vector2(0f, -height * 0.07f), new Vector2(height, height));
            cap._face = Draw.Sliced(root, "Face", Face, new Vector2(0f, height * 0.03f), new Vector2(height, height));
            cap._glyph = Draw.Image(root, "Glyph", ChallengeSprites.Arrow, Ink, new Vector2(0f, height * 0.03f), new Vector2(height, height) * 0.66f);
            var text = Draw.Group(root, "Letters", new Vector2(0f, height * 0.03f));
            cap._label = text.gameObject.AddComponent<TextMeshProUGUI>();
            var face = font != null ? font : Draw.TextFont;
            if (face != null) cap._label.font = face;
            cap._label.color = Ink;
            cap._label.alignment = TextAlignmentOptions.Center;
            cap._label.textWrappingMode = TextWrappingModes.NoWrap;
            cap._label.overflowMode = TextOverflowModes.Overflow;
            cap._label.raycastTarget = false;
            cap._label.fontStyle = FontStyles.Bold;
            TextPipe.On(cap._label);
            return cap;
        }

        /// <summary>Draws <paramref name="sign"/> as the device in hand has it.</summary>
        public void Show(KeySign sign) => Show(sign, Controls.Last == ControlDevice.Pad, Controls.Brand);

        public void Show(KeySign sign, bool pad, PadBrand brand)
        {
            string letters = pad ? PadLetters(sign, brand) : KeyLetters(sign);
            var drawing = letters != null ? null : pad ? PadDrawing(sign, brand) : KeyDrawing(sign);
            Width = 0f;
            _root.gameObject.SetActive(letters != null || drawing != null);
            if (letters == null && drawing == null) return;

            // A pad's face buttons and D-pad are round; its shoulders, and every key, are not.
            bool round = pad && (drawing != null || letters.Length == 1);
            var shape = round ? ChallengeSprites.Dot : ChallengeSprites.Rounded;
            var type = round ? Image.Type.Simple : Image.Type.Sliced;
            _lip.sprite = _face.sprite = shape;
            _lip.type = _face.type = type;
            _lip.pixelsPerUnitMultiplier = _face.pixelsPerUnitMultiplier = 100f / _height;
            _glyph.enabled = drawing != null;
            _label.enabled = letters != null;
            float width = _height;
            if (drawing != null)
            {
                _glyph.sprite = drawing;
            }
            else
            {
                _label.fontSize = _height * (letters.Length == 1 ? 0.62f : 0.46f);
                // Only SPACE is a word; the rest is what is printed on the key in every language.
                TextPipe.On(_label).Verbatim = sign != KeySign.Tap || pad;
                _label.text = letters;
                _label.rectTransform.sizeDelta = new Vector2(400f, _height);
                if (letters.Length > 1) width = Mathf.Max(_height, WidthOf(TextPipe.On(_label).Shown(letters)) + _height * 0.62f);
                _label.rectTransform.sizeDelta = new Vector2(width, _height);
            }

            _lip.rectTransform.sizeDelta = _face.rectTransform.sizeDelta = new Vector2(width, _height);
            Width = width;
        }

        /// <summary>
        /// How wide the letters are, from the font itself: a label that was made
        /// under something still switched off cannot measure its own text yet.
        /// </summary>
        private float WidthOf(string letters)
        {
            var font = _label.font;
            float scale = _label.fontSize / font.faceInfo.pointSize * font.faceInfo.scale;
            float width = 0f;
            foreach (char c in letters)
            {
                float advance = font.characterLookupTable.TryGetValue(c, out var known) ? known.glyph.metrics.horizontalAdvance * scale : _label.fontSize * 0.7f;
                width += advance + font.boldSpacing * 0.01f * _label.fontSize;
            }

            return width;
        }

        private static string KeyLetters(KeySign sign)
        {
            switch (sign)
            {
                case KeySign.Tap: return "SPACE";
                case KeySign.Health: return "H";
                case KeySign.Rage: return "R";
                case KeySign.Ability: return "Q";
                case KeySign.Trick: return "G";
                case KeySign.Satchel: return "I";
                case KeySign.Pact: return "T";
                case KeySign.Pause: return "P";
                case KeySign.Back: return "ESC";
                case KeySign.Confirm: return "ENTER";
                case KeySign.TabLeft: return "Q";
                case KeySign.TabRight: return "E";
                case KeySign.Numbers: return "1-6";
                default: return null;
            }
        }

        private static Sprite KeyDrawing(KeySign sign)
        {
            switch (sign)
            {
                case KeySign.Arrows: return ChallengeSprites.FourArrows;
                case KeySign.Sides: return ChallengeSprites.Icon(InputKind.Wiggle);
                case KeySign.Up: return ChallengeSprites.Arrow;
                case KeySign.Scroll: return ChallengeSprites.UpDown;
                default: return null;
            }
        }

        private static string PadLetters(KeySign sign, PadBrand brand)
        {
            switch (sign)
            {
                case KeySign.Trick:
                case KeySign.TabLeft: return brand == PadBrand.Shapes ? "L1" : brand == PadBrand.Swapped ? "L" : "LB";
                case KeySign.Ability:
                case KeySign.TabRight: return brand == PadBrand.Shapes ? "R1" : brand == PadBrand.Swapped ? "R" : "RB";
            }

            if (sign == KeySign.Pact) return brand == PadBrand.Letters ? "LS" : brand == PadBrand.Shapes ? "L3" : "L";
            if (brand == PadBrand.Shapes) return null;
            bool swapped = brand == PadBrand.Swapped;
            switch (sign)
            {
                case KeySign.Tap:
                case KeySign.Confirm: return swapped ? "B" : "A";
                case KeySign.Back: return swapped ? "A" : "B";
                case KeySign.Health: return swapped ? "Y" : "X";
                case KeySign.Rage: return swapped ? "X" : "Y";
                default: return null;
            }
        }

        private static Sprite PadDrawing(KeySign sign, PadBrand brand)
        {
            switch (sign)
            {
                case KeySign.Arrows: return ChallengeSprites.Dpad;
                case KeySign.Sides: return ChallengeSprites.Icon(InputKind.Wiggle);
                case KeySign.Up: return ChallengeSprites.Arrow;
                case KeySign.Scroll: return ChallengeSprites.UpDown;
                case KeySign.Pause: return ChallengeSprites.PadMenu;
                case KeySign.Satchel: return ChallengeSprites.PadView;
            }

            if (brand != PadBrand.Shapes) return null;
            switch (sign)
            {
                case KeySign.Tap:
                case KeySign.Confirm: return ChallengeSprites.PadCross;
                case KeySign.Back: return ChallengeSprites.PadCircle;
                case KeySign.Health: return ChallengeSprites.PadSquare;
                case KeySign.Rage: return ChallengeSprites.PadTriangle;
                default: return null;
            }
        }

        private static readonly KeySign[] JustTap = { KeySign.Tap };
        private static readonly KeySign[] JustArrows = { KeySign.Arrows };
        private static readonly KeySign[] JustSides = { KeySign.Sides };
        private static readonly KeySign[] JustUp = { KeySign.Up };
        private static readonly KeySign[] Aimed = { KeySign.Arrows, KeySign.Tap };
        private static readonly KeySign[] Picked = { KeySign.Sides, KeySign.Tap };

        /// <summary>The keys that answer a challenge, for its verb pill, its lesson and its Codex page.</summary>
        public static KeySign[] Answering(KeyboardStyle style, InputKind input, bool rows = false)
        {
            switch (style)
            {
                case KeyboardStyle.Lanes:
                case KeyboardStyle.Sides: return JustSides;
                case KeyboardStyle.Trace: return JustArrows;
                case KeyboardStyle.Cursor: return Aimed;
                case KeyboardStyle.Spots: return rows ? Aimed : Picked;
            }

            switch (input)
            {
                case InputKind.Swipe: return JustArrows;
                case InputKind.Flick: return JustUp;
                case InputKind.Drag:
                case InputKind.Wiggle: return JustSides;
                default: return JustTap;
            }
        }
    }
}
