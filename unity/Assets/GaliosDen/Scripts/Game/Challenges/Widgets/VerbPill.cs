using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Game.Gestures;
using GaliosDen.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.Challenges
{
    /// <summary>
    /// The pattern's verb over the enemy: TAP, HOLD, SWIPE ←, TRACE… in a
    /// carved pill (obsidian fill, gold trim, an icon for the way to answer).
    /// It pops in with a slight overshoot and rides with a small bob. A
    /// trailing arrow in the verb becomes a drawn arrow, so it never depends
    /// on the font having the glyph. Mirror-Handed heirs get a small badge.
    /// </summary>
    public sealed class VerbPill : MonoBehaviour
    {
        private const float Height = 104f;
        private const float Trim = 4f;
        private const float ShadowPad = 88f;
        private const float ShadowAlpha = 0.6f;
        private const float RuleGap = 10f;
        private const float RuleSize = 34f;
        private const float RuleWidth = 960f;
        private const float CapHeight = 68f;
        private const float CapGap = 10f;

        private RectTransform _root;
        private Image _trim;
        private Image _fill;
        private Image _icon;
        private Image _arrow;
        private Image _mirror;
        private TextMeshProUGUI _label;
        private TextMeshProUGUI _rule;
        private Image _rulePlate;
        private Image _ruleRim;
        private Image _shadow;
        private Vector2 _ruleAt;
        private float _age = -1f;
        private float _hideAge = -1f;
        private Vector2 _position;
        private bool _reduced;
        private float _width;
        private Vector2 _ruleSize;
        private readonly KeyCap[] _caps = new KeyCap[2];
        private KeySign[] _keys;
        private string _verb;
        private InputKind _input;
        private ChallengeTheme _theme;
        private bool _mirrored;
        private string _ruleText;
        private string _ruleByKeys;

        /// <summary>The keys drawn on the pill now: none while a finger or a mouse plays.</summary>
        public int KeysShown => Controls.ByKeys && _keys != null ? _keys.Length : 0;

        public bool Visible => _age >= 0f;

        /// <summary>The verb on the pill now.</summary>
        public string Text => _label != null ? _label.text : string.Empty;

        /// <summary>
        /// The space the pill and its rule line take, in stage units (the bob
        /// included), so judgement words can keep clear of it. False while hidden.
        /// </summary>
        public bool TryGetBounds(out Rect bounds)
        {
            if (_age < 0f || _hideAge >= 0f)
            {
                bounds = default;
                return false;
            }

            bounds = Rect.MinMaxRect(_position.x - HalfWidth, _position.y - BelowExtent, _position.x + HalfWidth, _position.y + AboveExtent);
            return true;
        }

        /// <summary>How far the pill reaches above its centre (its trim and the bob included).</summary>
        public const float AboveExtent = Height * 0.5f + Trim + 6f;

        /// <summary>Half the width of the pill or its rule line, whichever is wider.</summary>
        public float HalfWidth => Mathf.Max(_width + 8f, _ruleSize.x) * 0.5f;

        /// <summary>How far the pill and its rule line reach below the pill's centre (the bob included).</summary>
        public float BelowExtent => (_ruleSize.y > 0f ? _ruleSize.y * 0.5f - _ruleAt.y : Height * 0.5f + Trim) + 6f;

        public static VerbPill Create(UiKit ui, RectTransform parent)
        {
            var root = Draw.Group(parent, "Verb Pill");
            var pill = root.gameObject.AddComponent<VerbPill>();
            pill._root = root;
            UiArt.Build();
            pill._shadow = Draw.Image(root, "Shadow", UiArt.Shadow, new Color(0f, 0f, 0f, ShadowAlpha), new Vector2(0f, -6f), new Vector2(360 + ShadowPad, Height + ShadowPad));
            pill._shadow.type = Image.Type.Sliced;
            pill._trim = Draw.Sliced(root, "Trim", ChallengeTheme.Rim, Vector2.zero, new Vector2(360, Height + Trim * 2f));
            pill._fill = Draw.Sliced(root, "Fill", ChallengeTheme.Obsidian, Vector2.zero, new Vector2(352, Height));
            var shine = Draw.Sliced(pill._fill.rectTransform, "Shine", new Color(1f, 1f, 1f, 0.07f), new Vector2(0, Height * 0.25f), new Vector2(330, Height * 0.42f));
            shine.raycastTarget = false;
            pill._icon = Draw.Image(root, "Icon", ChallengeSprites.Icon(InputKind.Tap), Color.white, Vector2.zero, new Vector2(58, 58));
            pill._label = Draw.Display(ui, root, "Verb", "", 58, Vector2.zero, new Vector2(600, Height));
            pill._arrow = Draw.Image(root, "Arrow", ChallengeSprites.Arrow, Color.white, Vector2.zero, new Vector2(58, 58));
            pill._mirror = Draw.Image(root, "Mirror", ChallengeSprites.Icon(InputKind.Wiggle), Color.white, Vector2.zero, new Vector2(44, 44));
            pill._ruleRim = Draw.Sliced(root, "RuleRim", ChallengeTheme.Rim, Vector2.zero, new Vector2(980, 60));
            pill._rulePlate = Draw.Sliced(root, "RulePlate", ChallengeTheme.Obsidian, Vector2.zero, new Vector2(976, 56));
            pill._rule = Draw.Text(ui, root, "Rule", "", RuleSize, new Color(0.96f, 0.93f, 0.86f), Vector2.zero, new Vector2(RuleWidth, 50));
            pill._rule.textWrappingMode = TextWrappingModes.Normal;
            pill._rule.fontStyle = FontStyles.Normal;
            root.gameObject.SetActive(false);
            return pill;
        }

        /// <param name="verb">The challenge's verb; a trailing arrow (←, →, ↑, ↓) is drawn as a sprite.</param>
        /// <param name="rule">A one-line rule under the pill (event rooms); null for none.</param>
        /// <param name="keys">What answers it on a keyboard or a pad; drawn instead of the icon while one is in use.</param>
        /// <param name="ruleByKeys">The rule while a keyboard or a pad is in use; null for the same one.</param>
        public void Show(string verb, InputKind input, ChallengeTheme theme, bool mirrored, string rule, bool reducedMotion, KeySign[] keys = null, string ruleByKeys = null)
        {
            _reduced = reducedMotion;
            _verb = verb;
            _input = input;
            _theme = theme;
            _mirrored = mirrored;
            _ruleText = rule;
            _ruleByKeys = ruleByKeys ?? rule;
            _keys = keys;
            Lay();
            _age = 0f;
            _hideAge = -1f;
            _root.gameObject.SetActive(true);
            Apply(0f);
        }

        /// <summary>The player changed hands (a finger, the keys, a pad): the same pill, with that hand's keys.</summary>
        public void DrawKeysAgain()
        {
            if (Visible && _hideAge < 0f) Lay();
        }

        /// <summary>The keys side by side from <paramref name="left"/>; returns the room they take.</summary>
        private float LayKeys(float left, bool measure)
        {
            float x = 0f;
            for (int i = 0; i < _caps.Length; i++)
            {
                bool on = i < KeysShown;
                if (on && _caps[i] == null) _caps[i] = KeyCap.Create(_root, "Key" + i, CapHeight);
                if (_caps[i] == null) continue;
                if (!on)
                {
                    _caps[i].gameObject.SetActive(false);
                    continue;
                }

                if (measure) _caps[i].Show(_keys[i]);
                _caps[i].Rect.anchoredPosition = new Vector2(left + x + _caps[i].Width * 0.5f, 0f);
                x += _caps[i].Width + CapGap;
            }

            return x;
        }

        private void Lay()
        {
            string verb = _verb;
            var input = _input;
            var theme = _theme;
            bool mirrored = _mirrored;
            string rule = Controls.ByKeys ? _ruleByKeys : _ruleText;
            var arrow = SwipeDirection.None;
            string text = verb ?? string.Empty;
            if (text.Length > 0)
            {
                arrow = ArrowOf(text[text.Length - 1]);
                if (arrow != SwipeDirection.None) text = text.Substring(0, text.Length - 1).TrimEnd();
            }

            _label.text = text;
            Draw.GoldFill(_label, theme);
            _label.ForceMeshUpdate();
            float textWidth = Mathf.Max(80f, _label.preferredWidth);
            float keySpace = LayKeys(0f, true);
            _icon.enabled = keySpace <= 0f;
            float iconSpace = keySpace > 0f ? keySpace + 8f : 74f;
            float arrowSpace = arrow != SwipeDirection.None ? 70f : 0f;
            float mirrorSpace = mirrored && arrow != SwipeDirection.None ? 52f : 0f;
            float width = 48f + iconSpace + textWidth + arrowSpace + mirrorSpace;

            _trim.color = theme.Pick(ChallengeTheme.Rim);
            _ruleRim.color = theme.Pick(ChallengeTheme.Rim);
            _width = width;
            _trim.rectTransform.sizeDelta = new Vector2(width + Trim * 2f, Height + Trim * 2f);
            _shadow.rectTransform.sizeDelta = new Vector2(width + ShadowPad, Height + ShadowPad);
            _fill.rectTransform.sizeDelta = new Vector2(width, Height);
            float left = -width * 0.5f + 24f;
            _icon.sprite = ChallengeSprites.Icon(input);
            _icon.color = theme.GoldPale;
            _icon.rectTransform.anchoredPosition = new Vector2(left + 30f, 0);
            LayKeys(left, false);
            _label.rectTransform.anchoredPosition = new Vector2(left + iconSpace + textWidth * 0.5f, 2f);
            _arrow.gameObject.SetActive(arrow != SwipeDirection.None);
            _arrow.color = theme.GoldPale;
            _arrow.rectTransform.anchoredPosition = new Vector2(left + iconSpace + textWidth + 40f, 0);
            _arrow.rectTransform.localEulerAngles = new Vector3(0, 0, Draw.ArrowAngle(arrow));
            _mirror.gameObject.SetActive(mirrorSpace > 0f);
            _mirror.color = theme.Teal;
            _mirror.rectTransform.anchoredPosition = new Vector2(left + iconSpace + textWidth + arrowSpace + 30f, 0);
            _rule.text = rule ?? string.Empty;
            _rule.gameObject.SetActive(!string.IsNullOrEmpty(rule));
            _rulePlate.gameObject.SetActive(!string.IsNullOrEmpty(rule));
            _ruleRim.gameObject.SetActive(!string.IsNullOrEmpty(rule));
            _ruleSize = Vector2.zero;
            if (!string.IsNullOrEmpty(rule))
            {
                // Measured as shown, in the player's language. A second line grows the plate down, never up into the pill.
                float wrap = Balanced(rule);
                var size = TextPipe.Preferred(_rule, rule, wrap);
                _ruleSize = new Vector2(Mathf.Min(1020f, size.x + 56f), Mathf.Max(60f, size.y + 20f));
                _ruleAt = new Vector2(0f, -Height * 0.5f - Trim - RuleGap - _ruleSize.y * 0.5f);
                _ruleRim.rectTransform.sizeDelta = _ruleSize;
                _rulePlate.rectTransform.sizeDelta = _ruleSize - new Vector2(4f, 4f);
                _rule.rectTransform.sizeDelta = new Vector2(wrap, _ruleSize.y);
                _ruleRim.rectTransform.anchoredPosition = _ruleAt;
                _rulePlate.rectTransform.anchoredPosition = _ruleAt;
                _rule.rectTransform.anchoredPosition = _ruleAt;
            }
        }

        /// <summary>The width that breaks a long rule into even lines, so no last word stands alone under it.</summary>
        private float Balanced(string rule)
        {
            float whole = TextPipe.Preferred(_rule, rule).x;
            if (whole <= RuleWidth) return RuleWidth;
            float height = TextPipe.Preferred(_rule, rule, RuleWidth).y;
            int lines = Mathf.CeilToInt(whole / RuleWidth);
            for (float width = whole / lines + 24f; width < RuleWidth; width += 24f)
            {
                if (TextPipe.Preferred(_rule, rule, width).y <= height + 1f) return width;
            }

            return RuleWidth;
        }

        public void Hide()
        {
            if (_age < 0f || _hideAge >= 0f) return;
            _hideAge = 0f;
        }

        public void HideNow()
        {
            _age = -1f;
            _hideAge = -1f;
            _root.gameObject.SetActive(false);
        }

        /// <summary>Where the pill sits, in stage units; called every frame by the presenter.</summary>
        public void Follow(Vector2 stagePosition) => _position = stagePosition;

        private void Update()
        {
            if (_age < 0f) return;
            float dt = Time.unscaledDeltaTime;
            _age += dt;
            if (_hideAge >= 0f)
            {
                _hideAge += dt;
                if (_hideAge >= 0.16f)
                {
                    HideNow();
                    return;
                }
            }

            Apply(dt);
        }

        private void Apply(float dt)
        {
            float pop = Draw.EaseOutBack(_age / 0.2f);
            float scale = Mathf.LerpUnclamped(0.55f, 1f, pop);
            float alpha = Mathf.Clamp01(_age / 0.08f);
            if (_hideAge >= 0f)
            {
                float k = Mathf.Clamp01(_hideAge / 0.16f);
                scale *= 1f - 0.15f * k * k;
                alpha *= 1f - k;
            }

            float bob = _reduced ? 0f : Mathf.Sin(_age * 3.1f) * 6f;
            _root.anchoredPosition = _position + new Vector2(0, bob);
            _root.localScale = new Vector3(scale, scale, 1f);
            SetAlpha(alpha);
        }

        private void SetAlpha(float alpha)
        {
            _label.alpha = alpha;
            _rule.alpha = alpha;
            SetAlpha(_rulePlate, alpha * 0.86f);
            SetAlpha(_ruleRim, alpha * 0.4f);
            SetAlpha(_shadow, alpha * ShadowAlpha);
            SetAlpha(_trim, alpha * 0.95f);
            SetAlpha(_fill, alpha * 0.9f);
            SetAlpha(_icon, alpha);
            SetAlpha(_arrow, alpha);
            SetAlpha(_mirror, alpha);
            for (int i = 0; i < _caps.Length; i++) if (_caps[i] != null) _caps[i].Alpha = alpha;
        }

        private static void SetAlpha(Graphic graphic, float alpha)
        {
            var c = graphic.color;
            if (Mathf.Approximately(c.a, alpha)) return;
            c.a = alpha;
            graphic.color = c;
        }

        public static SwipeDirection ArrowOf(char c)
        {
            switch (c)
            {
                case '←': return SwipeDirection.Left;
                case '→': return SwipeDirection.Right;
                case '↑': return SwipeDirection.Up;
                case '↓': return SwipeDirection.Down;
                default: return SwipeDirection.None;
            }
        }
    }
}
