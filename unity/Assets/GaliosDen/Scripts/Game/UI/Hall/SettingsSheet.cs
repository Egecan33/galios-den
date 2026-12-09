using System;
using GaliosDen.Game.Art;
using GaliosDen.Game.Platform;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The cog's sheet: sound and reduced motion as switches, and the controls
    /// in one line. On a phone the keyboard line gives its place to a third
    /// switch, haptics. Below them, the online boards' switch.
    /// </summary>
    public sealed class SettingsSheet : MonoBehaviour
    {
        private UiContext _ui;
        private RectTransform _root;
        private CanvasGroup _group;
        private RectTransform _card;
        private SwitchView _sound;
        private SwitchView _motion;
        private SwitchView _haptics;
        private SwitchView _online;
        private bool _syncing;

        public event Action<bool> SoundChanged;
        public event Action<bool> ReducedMotionChanged;
        public event Action<bool> HapticsChanged;

        /// <summary>The player turned the online boards on or off.</summary>
        public event Action<bool> OnlineChanged;

        /// <summary>The player confirmed that every first-time card should show again.</summary>
        public event Action TipsReset;

        private const string ResetHint = "Show every first-time card again";
        private const float OnlineRowY = -700f;
        private const float ResetRowY = -860f;
        private const float CreditsRowY = -1020f;
        private RectTransform _confirm;
        private CanvasGroup _confirmGroup;
        private TextMeshProUGUI _resetHint;

        /// <summary>True while "Reset all tips?" is asking.</summary>
        public bool ConfirmOpen => _confirm != null && _confirm.gameObject.activeSelf;

        /// <summary>The haptics switch exists (the sheet was built on a phone).</summary>
        public bool HasHaptics => _haptics != null;

        /// <summary>The Credits row was tapped; the sheet has closed itself.</summary>
        public event Action CreditsRequested;

        public bool Open => _root.gameObject.activeSelf;

        public static SettingsSheet Create(UiContext ui)
        {
            var root = UiKit.Stretch(ui.Overlay, "Settings");
            UiKit.SubCanvas(root, true);
            var sheet = root.gameObject.AddComponent<SettingsSheet>();
            sheet._ui = ui;
            sheet._root = root;
            sheet.Build();
            root.gameObject.SetActive(false);
            return sheet;
        }

        private void Build()
        {
            _group = _root.gameObject.AddComponent<CanvasGroup>();
            var scrim = _ui.Chrome.Scrim(_root, "Scrim", 0.72f);
            var close = scrim.gameObject.AddComponent<Button>();
            close.transition = Selectable.Transition.None;
            close.onClick.AddListener(Close);

            _card = _ui.Chrome.Panel(_root, "Card", new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(940, 1300));
            var block = _card.gameObject.AddComponent<Image>();
            block.color = new Color(0, 0, 0, 0);
            var title = _ui.Type.Text(_card, "Title", "SETTINGS", TextStyle.Subheading, new Vector2(0.5f, 1f), new Vector2(0, -70), new Vector2(800, 64));
            _ui.Type.Gold(title, glow: false);
            title.characterSpacing = 6f;
            _ui.Chrome.Divider(_card, new Vector2(0.5f, 1f), new Vector2(0, -122), 600f, 0.6f);

            _sound = Row(-220, IconId.SoundOn, "Sound", "Music and effects", on =>
            {
                if (!_syncing) SoundChanged?.Invoke(on);
            });
            _motion = Row(-380, IconId.Motion, "Reduced motion", "Calmer camera, no shakes or flashes", on =>
            {
                if (!_syncing) ReducedMotionChanged?.Invoke(on);
            });

            if (Phone.IsHandheld)
            {
                _haptics = Row(-540, IconId.Star, "Haptics", "A tap on a Perfect, a thump on a hit", on =>
                {
                    if (!_syncing) HapticsChanged?.Invoke(on);
                });
            }
            else
            {
                var keys = _ui.Type.Text(_card, "Keys", "Strike: tap, click, SPACE or J  ·  Potions: H and R  ·  Pause: P or ESC", TextStyle.Caption,
                    new Vector2(0.5f, 1f), new Vector2(0, -520), new Vector2(820, 90));
                keys.color = TypeKit.Faint;
                keys.fontSize = 25;
            }
            _online = Row(OnlineRowY, IconId.Podium, "Online boards", "Share your house name and score", on =>
            {
                if (!_syncing) OnlineChanged?.Invoke(on);
            });
            CreditsRow(CreditsRowY);

            ResetRow(ResetRowY);
            _ui.Chrome.Button(_card, "Close", "DONE", new Vector2(0.5f, 0f), new Vector2(0, 100), new Vector2(520, 116), ButtonKind.Secondary, Close, IconId.Check);
            BuildConfirm();
        }

        /// <summary>"Reset tips": an action, not a switch, so it carries a button and asks before it acts.</summary>
        private void ResetRow(float y)
        {
            var row = _ui.Chrome.Panel(_card, "Reset tips", new Vector2(0.5f, 1f), new Vector2(0, y), new Vector2(840, 136), PanelStyle.Row);
            _ui.Chrome.Medallion(row, "Icon", new Vector2(0, 0.5f), new Vector2(72, 0), 84, IconId.Reroll, Palette.Hex(0x2C2337), UiColors.Gold);
            var label = _ui.Type.Text(row, "Name", "Reset tips", TextStyle.BodyStrong, new Vector2(0, 0.5f), new Vector2(140 + 210, 18), new Vector2(420, 44), TextAlignmentOptions.Left);
            label.fontSize = 34;
            _resetHint = _ui.Type.Text(row, "Hint", ResetHint, TextStyle.Caption, new Vector2(0, 0.5f), new Vector2(140 + 210, -26), new Vector2(420, 36), TextAlignmentOptions.Left);
            _resetHint.fontSize = 24;
            _resetHint.color = TypeKit.Parchment;
            _resetHint.textWrappingMode = TextWrappingModes.NoWrap;
            _resetHint.overflowMode = TextOverflowModes.Ellipsis;
            _ui.Chrome.Button(row, "Reset", "RESET", new Vector2(1, 0.5f), new Vector2(-136, 0), new Vector2(232, 100), ButtonKind.Secondary, AskResetTips);
        }

        private void BuildConfirm()
        {
            _confirm = UiKit.Stretch(_root, "Confirm reset");
            _confirmGroup = _confirm.gameObject.AddComponent<CanvasGroup>();
            var scrim = _ui.Chrome.Scrim(_confirm, "Scrim", 0.66f);
            var cancel = scrim.gameObject.AddComponent<Button>();
            cancel.transition = Selectable.Transition.None;
            cancel.onClick.AddListener(CancelReset);

            var panel = _ui.Chrome.Panel(_confirm, "Card", new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(880, 640));
            var block = panel.gameObject.AddComponent<Image>();
            block.color = new Color(0, 0, 0, 0);
            var title = _ui.Type.Text(panel, "Title", "RESET ALL TIPS?", TextStyle.Subheading, new Vector2(0.5f, 1f), new Vector2(0, -84), new Vector2(780, 64));
            _ui.Type.Gold(title, glow: false);
            title.characterSpacing = 4f;
            _ui.Chrome.Divider(panel, new Vector2(0.5f, 1f), new Vector2(0, -136), 520f, 0.6f);
            var body = _ui.Type.Text(panel, "Body",
                "Every first-time card and the opening hints will show again, as if you were seeing them for the first time.\n\nYour family, gold, gear and Codex are not touched.",
                TextStyle.Body, new Vector2(0.5f, 1f), new Vector2(0, -268), new Vector2(760, 220));
            body.fontSize = 30;
            body.color = TypeKit.Parchment;
            _ui.Chrome.Button(panel, "Yes", "RESET TIPS", new Vector2(0.5f, 0f), new Vector2(0, 212), new Vector2(600, 116), ButtonKind.Primary, ConfirmReset, IconId.Reroll);
            _ui.Chrome.Button(panel, "No", "KEEP THEM", new Vector2(0.5f, 0f), new Vector2(0, 84), new Vector2(600, 104), ButtonKind.Secondary, CancelReset);
            _confirm.gameObject.SetActive(false);
        }

        /// <summary>Asks "Reset all tips?"; nothing changes until <see cref="ConfirmReset"/>.</summary>
        public void AskResetTips()
        {
            _ui.Play(UiCue.Click);
            _confirm.gameObject.SetActive(true);
            _confirm.SetAsLastSibling();
            Motion.Fade(_confirmGroup, 0f, 1f, 0.16f);
        }

        /// <summary>The player said yes: every tip will show again.</summary>
        public void ConfirmReset()
        {
            if (!ConfirmOpen) return;
            _confirm.gameObject.SetActive(false);
            _resetHint.text = "Done. Every tip will show again.";
            _ui.Play(UiCue.Reveal);
            TipsReset?.Invoke();
        }

        public void CancelReset()
        {
            if (!ConfirmOpen) return;
            _ui.Play(UiCue.Click);
            _confirm.gameObject.SetActive(false);
        }

        private SwitchView Row(float y, IconId icon, string name, string hint, Action<bool> changed)
        {
            var row = _ui.Chrome.Panel(_card, name, new Vector2(0.5f, 1f), new Vector2(0, y), new Vector2(840, 136), PanelStyle.Row);
            _ui.Chrome.Medallion(row, "Icon", new Vector2(0, 0.5f), new Vector2(72, 0), 84, icon, Palette.Hex(0x2C2337), UiColors.Gold);
            var label = _ui.Type.Text(row, "Name", name, TextStyle.BodyStrong, new Vector2(0, 0.5f), new Vector2(140 + 230, 18), new Vector2(460, 44), TextAlignmentOptions.Left);
            label.fontSize = 34;
            var sub = _ui.Type.Text(row, "Hint", hint, TextStyle.Caption, new Vector2(0, 0.5f), new Vector2(140 + 230, -26), new Vector2(460, 36), TextAlignmentOptions.Left);
            sub.fontSize = 24;
            sub.color = TypeKit.Parchment;
            sub.textWrappingMode = TextWrappingModes.NoWrap;
            sub.overflowMode = TextOverflowModes.Ellipsis;
            return SwitchView.Create(row, "Switch", new Vector2(1, 0.5f), new Vector2(-90, 0), on =>
            {
                _ui.Play(UiCue.Toggle);
                changed(on);
            });
        }

        /// <summary>The row that opens the credits: the same row as the switches, with a chevron where the switch would be.</summary>
        private void CreditsRow(float y)
        {
            var row = _ui.Chrome.Panel(_card, "CreditsRow", new Vector2(0.5f, 1f), new Vector2(0, y), new Vector2(840, 136), PanelStyle.Row);
            var hit = row.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            var button = row.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = hit;
            button.onClick.AddListener(() =>
            {
                Close();
                CreditsRequested?.Invoke();
            });
            _ui.Chrome.Medallion(row, "Icon", new Vector2(0, 0.5f), new Vector2(72, 0), 84, IconId.Book, Palette.Hex(0x2C2337), UiColors.Gold);
            var label = _ui.Type.Text(row, "Name", "Credits", TextStyle.BodyStrong, new Vector2(0, 0.5f), new Vector2(140 + 230, 18), new Vector2(460, 44), TextAlignmentOptions.Left);
            label.fontSize = 34;
            var sub = _ui.Type.Text(row, "Hint", "The makers, and your family", TextStyle.Caption, new Vector2(0, 0.5f), new Vector2(140 + 230, -26), new Vector2(460, 36), TextAlignmentOptions.Left);
            sub.fontSize = 24;
            sub.color = TypeKit.Parchment;
            sub.textWrappingMode = TextWrappingModes.NoWrap;
            sub.overflowMode = TextOverflowModes.Ellipsis;
            _ui.Chrome.Icon(row, "Chevron", IconId.ChevronRight, new Vector2(1, 0.5f), new Vector2(-90, 0), 56, UiColors.Gold);
        }

        /// <summary>The online boards' switch (tests).</summary>
        public SwitchView OnlineSwitch => _online;

        public void Show(bool soundOn, bool reducedMotion, bool haptics = true, bool online = true)
        {
            _syncing = true;
            _online.Set(online, true);
            _sound.Set(soundOn, true);
            _motion.Set(reducedMotion, true);
            if (_haptics != null) _haptics.Set(haptics, true);
            _syncing = false;
            _resetHint.text = ResetHint;
            _confirm.gameObject.SetActive(false);
            _root.gameObject.SetActive(true);
            _root.SetAsLastSibling();
            Motion.Fade(_group, 0f, 1f, 0.2f);
            Motion.Scale(_card, 0.9f, 1f, 0.3f, Ease.OutBack);
        }

        public void Close()
        {
            if (!Open) return;
            if (ConfirmOpen)
            {
                // Back or a tap outside answers the question first: no.
                CancelReset();
                return;
            }

            _ui.Play(UiCue.Click);
            Motion.Fade(_group, 1f, 0f, 0.16f, Ease.InCubic, 0f, true);
        }
    }
}
