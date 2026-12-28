using System;
using GaliosDen.Core.Live;
using GaliosDen.Core.Meta;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The Today banner at the top of the Descend page, under the header:
    /// the Hearth's flame with the streak, how many deeds are done, and the
    /// rule of the day. One tap opens the Today sheet. A gift or a deed
    /// waiting to be claimed lights a dot and makes the flame breathe
    /// (still under Reduced Motion). It sits far from DESCEND.
    /// </summary>
    public sealed class TodayBanner : MonoBehaviour
    {
        public const float Height = 148f;

        private UiContext _ui;
        private RectTransform _rt;
        private Medallion _flame;
        private TextMeshProUGUI _streak, _line, _rule;
        private TextMeshProUGUI[] _lines;
        private Image _dot;
        private bool _waiting;
        private float _age;

        public event Action Tapped;

        public RectTransform Rect => _rt;

        /// <summary>A gift or a finished deed is waiting.</summary>
        public bool Waiting => _waiting;

        public string Text => _line.text + " / " + _rule.text;

        public static TodayBanner Create(UiContext ui, RectTransform parent)
        {
            var rt = ui.Chrome.Panel(parent, "TodayBanner", new Vector2(0.5f, 1f), new Vector2(0, -Height * 0.5f - 14f), new Vector2(1080f - UiSpace.Edge * 2f, Height), PanelStyle.Row);
            var banner = rt.gameObject.AddComponent<TodayBanner>();
            banner._ui = ui;
            banner._rt = rt;
            var hit = rt.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            var button = rt.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = hit;
            button.onClick.AddListener(banner.Press);

            var left = new Vector2(0, 0.5f);
            banner._flame = ui.Chrome.Medallion(rt, "Flame", left, new Vector2(78, 0), 108, IconId.Flame, Palette.Hex(0x4A2A1A), Palette.Flame);
            var kicker = Line(rt, "Kicker", ui, TextStyle.Label, 42f, UiSpace.MinText);
            kicker.text = "TODAY IN GABALIO'S DEN";
            kicker.color = UiColors.Gold;
            kicker.characterSpacing = 4f;
            banner._line = Line(rt, "Line", ui, TextStyle.BodyStrong, 0f, 34f);
            banner._rule = Line(rt, "Rule", ui, TextStyle.Caption, -42f, UiSpace.MinText);
            banner._rule.color = TypeKit.Parchment;
            banner._lines = new[] { kicker, banner._line, banner._rule };
            // The streak stands alone at the right, where it can be read, not across the flame.
            banner._streak = ui.Type.Text(rt, "Streak", "", TextStyle.Label, new Vector2(1, 0.5f), new Vector2(-92, 0), new Vector2(200, 40), TextAlignmentOptions.Right);
            banner._streak.rectTransform.pivot = new Vector2(1, 0.5f);
            banner._streak.fontSize = UiSpace.MinText;
            banner._streak.characterSpacing = 2f;
            banner._streak.color = UiColors.Gold;
            banner._streak.textWrappingMode = TextWrappingModes.NoWrap;
            ui.Chrome.Icon(rt, "Open", IconId.ChevronRight, new Vector2(1, 0.5f), new Vector2(-50, 0), 46, UiColors.Gold);
            banner._dot = ui.Chrome.Sprite(rt, "Dot", UiArt.Disc, new Vector2(0, 0.5f), new Vector2(122, 42), new Vector2(24, 24), UiColors.Gold);
            banner._dot.raycastTarget = false;
            return banner;
        }

        private const float TextX = 152f;

        private static TextMeshProUGUI Line(RectTransform rt, string name, UiContext ui, TextStyle style, float y, float size)
        {
            var text = ui.Type.Text(rt, name, "", style, new Vector2(0, 0.5f), new Vector2(TextX, y), new Vector2(740, 42), TextAlignmentOptions.Left);
            text.rectTransform.pivot = new Vector2(0, 0.5f);
            text.fontSize = size;
            text.enableAutoSizing = true;
            text.fontSizeMin = UiSpace.MinText;
            text.fontSizeMax = size;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            return text;
        }

        public void Refresh(Progression family)
        {
            if (family == null) return;
            var live = family.Live;
            live.Refresh();
            int day = live.Day;
            int streak = live.Hearth.ShownStreak(day);
            bool gift = live.CanClaimHearth;
            int done = 0, claimable = 0;
            foreach (var deed in live.Deeds.Daily)
            {
                if (deed.Done) done++;
                if (deed.CanClaim) claimable++;
            }

            foreach (var deed in live.Deeds.Weekly)
            {
                if (deed.CanClaim) claimable++;
            }

            _waiting = gift || claimable > 0;
            _streak.text = streak > 0 ? streak + (streak == 1 ? " DAY" : " DAYS") : string.Empty;
            float streakWidth = streak > 0 ? Mathf.Ceil(TextPipe.Preferred(_streak, _streak.text).x) + 4f : 0f;
            _streak.rectTransform.sizeDelta = new Vector2(streakWidth, 40f);
            float room = _rt.sizeDelta.x - TextX - 92f - (streakWidth > 0f ? streakWidth + UiSpace.M : 0f);
            foreach (var text in _lines) text.rectTransform.sizeDelta = new Vector2(room, 42f);
            string first = gift ? "Your gift is ready" : claimable > 0 ? (claimable == 1 ? "A deed to claim" : claimable + " deeds to claim") : "House Rank " + live.Rank;
            _line.text = $"{first}  ·  Deeds {done}/{live.Deeds.Daily.Count}";
            _rule.text = "Rule of the day: " + live.Mutator.Name;
            _dot.enabled = _waiting;
            _flame.SetGlow(Palette.Flame, gift ? 0.45f : 0.1f);
            _flame.Icon.color = gift ? Palette.Flame : UiColors.Gold.WithAlpha(0.8f);
        }

        public void Press()
        {
            _ui.Play(UiCue.Click);
            Motion.Punch(_rt, 0.03f, 0.18f);
            Tapped?.Invoke();
        }

        private void Update()
        {
            if (!_waiting || Motion.Reduced) return;
            _age += Time.unscaledDeltaTime;
            float s = 1f + 0.05f * Mathf.Sin(_age * 3.2f);
            _flame.transform.localScale = new Vector3(s, s, 1f);
        }
    }
}
