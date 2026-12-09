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
    /// switch, haptics.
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
        private bool _syncing;

        public event Action<bool> SoundChanged;
        public event Action<bool> ReducedMotionChanged;
        public event Action<bool> HapticsChanged;

        /// <summary>The haptics switch exists (the sheet was built on a phone).</summary>
        public bool HasHaptics => _haptics != null;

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

            _card = _ui.Chrome.Panel(_root, "Card", new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(940, 820));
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

            _ui.Chrome.Button(_card, "Close", "DONE", new Vector2(0.5f, 0f), new Vector2(0, 100), new Vector2(520, 116), ButtonKind.Secondary, Close, IconId.Check);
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
            sub.enableWordWrapping = false;
            sub.overflowMode = TextOverflowModes.Ellipsis;
            return SwitchView.Create(row, "Switch", new Vector2(1, 0.5f), new Vector2(-90, 0), on =>
            {
                _ui.Play(UiCue.Toggle);
                changed(on);
            });
        }

        public void Show(bool soundOn, bool reducedMotion, bool haptics = true)
        {
            _syncing = true;
            _sound.Set(soundOn, true);
            _motion.Set(reducedMotion, true);
            if (_haptics != null) _haptics.Set(haptics, true);
            _syncing = false;
            _root.gameObject.SetActive(true);
            _root.SetAsLastSibling();
            Motion.Fade(_group, 0f, 1f, 0.2f);
            Motion.Scale(_card, 0.9f, 1f, 0.3f, Ease.OutBack);
        }

        public void Close()
        {
            if (!Open) return;
            _ui.Play(UiCue.Click);
            Motion.Fade(_group, 1f, 0f, 0.16f, Ease.InCubic, 0f, true);
        }
    }
}
