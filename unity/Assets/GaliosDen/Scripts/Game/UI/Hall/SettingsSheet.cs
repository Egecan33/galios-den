using System;
using GaliosDen.Game.Art;
using GaliosDen.Game.Platform;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The cog's sheet, in groups: language and sound, how it plays, the house,
    /// and last and apart the one row that cannot be undone. On a phone the
    /// keyboard line gives its place to a switch, haptics.
    /// </summary>
    public sealed class SettingsSheet : MonoBehaviour
    {
        private UiContext _ui;
        private RectTransform _root;
        private CanvasGroup _group;
        private RectTransform _card;
        private LevelSlider _music;
        private LevelSlider _effects;
        private CarvedButton _mute;
        private bool _soundOn = true;
        private SwitchView _motion;
        private SwitchView _haptics;
        private SwitchView _tips;
        private SwitchView _visualCues;
        private ResetProgressSheet _resetAll;
        private CarvedButton _resetAllButton;
        private SwitchView _online;
        private RectTransform _confirmPanel;
        private TextMeshProUGUI _confirmBody;
        private CarvedButton _confirmYes;
        private CarvedButton _confirmOnly;
        private bool _syncing;

        /// <summary>The round button beside the title: false mutes everything and leaves both sliders where they are.</summary>
        public event Action<bool> SoundChanged;

        /// <summary>A slider was let go: the level to save. A slider moved while the game is muted unmutes it.</summary>
        public event Action<int> MusicLevelChanged;
        public event Action<int> EffectsLevelChanged;

        /// <summary>A slider under a finger: the music and effects levels to be heard now, not yet to be saved.</summary>
        public event Action<int, int> LevelsMoving;
        public event Action<bool> ReducedMotionChanged;
        public event Action<bool> HapticsChanged;

        /// <summary>The Tips switch was flipped: off, no first-time card interrupts play.</summary>
        public event Action<bool> TipsChanged;

        /// <summary>"Visual sound cues": the beats of a game played by ear show on screen with the sound on too.</summary>
        public event Action<bool> VisualCuesChanged;

        /// <summary>A language was chosen in the Language sheet (its code).</summary>
        public event Action<string> LanguageChosen;

        /// <summary>The saved language, for the Language row and sheet.</summary>
        public Func<string> CurrentLanguage { get; set; }

        /// <summary>The saved graphics choice, for the Graphics row.</summary>
        public Func<GraphicsChoice> CurrentGraphics { get; set; }

        /// <summary>The Graphics row was tapped: Auto, High, Light, and round again. It takes effect at once.</summary>
        public event Action<GraphicsChoice> GraphicsChosen;

        private TextMeshProUGUI _graphicsHint;

        /// <summary>The Music row was tapped beside its slider: the track list.</summary>
        public event Action MusicRequested;

        /// <summary>The third question of "Reset all progress" was answered yes; the sheet has closed itself.</summary>
        public event Action ProgressReset;

        /// <summary>Asked before "Reset all progress" opens: false while a descent is on screen.</summary>
        public Func<bool> ResetAllowed { get; set; }

        /// <summary>The founder's name, for the second question.</summary>
        public Func<string> FounderName { get; set; }

        /// <summary>The player turned the online part (boards and cloud save) on or off.</summary>
        public event Action<bool> OnlineChanged;

        /// <summary>The player confirmed that every first-time card should show again.</summary>
        public event Action TipsReset;

        private const string ResetHint = "Show every first-time card again";
        private RectTransform _confirm;
        private CanvasGroup _confirmGroup;
        private TextMeshProUGUI _resetHint;

        /// <summary>True while "Reset all tips?" is asking.</summary>
        public bool ConfirmOpen => _confirm != null && _confirm.gameObject.activeSelf;

        /// <summary>The haptics switch exists (the sheet was built on a phone).</summary>
        public bool HasHaptics => _haptics != null;

        /// <summary>The Credits row was tapped; the sheet has closed itself.</summary>
        public event Action CreditsRequested;

        public bool Open => SheetMotion.Up(_root);

        public static SettingsSheet Create(UiContext ui)
        {
            var root = UiKit.Stretch(ui.Overlay, "Settings");
            UiKit.SubCanvas(root, true);
            var sheet = root.gameObject.AddComponent<SettingsSheet>();
            sheet._ui = ui;
            sheet._root = root;
            sheet.Build();
            root.gameObject.SetActive(false);
            BackStack.Register(root, () => sheet.Open, () => sheet.Close());
            return sheet;
        }

        // Rows top to bottom, in canvas units from the card's top edge; one step apart.
        private const float RowStep = 128f;
        private const float RowHeight = 122f;
        private const float FirstRowY = -190f;

        /// <summary>The space between two groups: language and sound, play, the house, and the one dangerous row.</summary>
        private const float GroupGap = 18f;

        /// <summary>The same edge every sheet of the Hall keeps: 40 units from the screen's side.</summary>
        private const float CardWidth = 1000f;
        private const float RowWidth = 900f;
        private const float WordsWidth = 600f;
        private const float WordsX = 136f + WordsWidth * 0.5f;

        private static float RowY(int index, int group) => FirstRowY - index * RowStep - group * GroupGap;

        /// <summary>The card's height: the ordinary rows, a gap, the dangerous row, then CREDITS and DONE. A 390 by 664 page shows it at full size.</summary>
        public const float CardHeight = 1892f;

        private void Build()
        {
            _group = _root.gameObject.AddComponent<CanvasGroup>();
            var scrim = _ui.Chrome.Scrim(_root, "Scrim", 0.72f);
            var close = scrim.gameObject.AddComponent<Button>();
            close.transition = Selectable.Transition.None;
            close.onClick.AddListener(Close);

            _card = _ui.Chrome.Panel(_root, "Card", new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(CardWidth, CardHeight));
            var block = _card.gameObject.AddComponent<Image>();
            block.color = new Color(0, 0, 0, 0);
            var title = _ui.Type.Text(_card, "Title", "SETTINGS", TextStyle.Subheading, new Vector2(0.5f, 1f), new Vector2(0, -60), new Vector2(800, 64));
            _ui.Type.Gold(title, glow: false);
            title.characterSpacing = 6f;
            _ui.Chrome.Divider(_card, new Vector2(0.5f, 1f), new Vector2(0, -106), 600f, 0.6f);
            _mute = _ui.Chrome.Button(_card, "Mute", null, new Vector2(1, 1), new Vector2(-104, -64), new Vector2(104, 104), ButtonKind.Secondary, () => SoundChanged?.Invoke(!_soundOn), IconId.SoundOn);

            // First, so a player who cannot read the current language finds it at once.
            _languageHint = LinkRow(_card, "LanguageRow", RowY(0, 0), IconId.Scroll, "Language", "English", OpenLanguages);
            TextPipe.Keep(_languageHint);
            _music = LevelRow("MusicRow", RowY(1, 0), IconId.Music, "Music", "Track list", () => MusicRequested?.Invoke());
            _effects = LevelRow("EffectsRow", RowY(2, 0), IconId.SoundOn, "Effects", "Fights, rooms", null);
            _music.Moving += _ => Heard();
            _effects.Moving += _ => Heard();
            _music.Changed += level => MusicLevelChanged?.Invoke(level);
            _effects.Changed += level =>
            {
                EffectsLevelChanged?.Invoke(level);
                _ui.Play(UiCue.Toggle); // heard at the level just chosen
            };
            _visualCues = Row(RowY(3, 0), IconId.Eye, "Visual sound cues", "See the beats you would hear", on =>
            {
                if (!_syncing) VisualCuesChanged?.Invoke(on);
            });
            _motion = Row(RowY(4, 1), IconId.Motion, "Reduced motion", "Calmer camera, no shakes or flashes", on =>
            {
                if (!_syncing) ReducedMotionChanged?.Invoke(on);
            });

            _graphicsHint = LinkRow(_card, "GraphicsRow", RowY(5, 1), IconId.Star, "Graphics", GraphicsHint(GraphicsChoice.Auto), NextGraphics);

            if (Phone.IsHandheld)
            {
                _haptics = Row(RowY(6, 1), IconId.Star, "Haptics", "A tap on a Perfect, a thump on a hit", on =>
                {
                    if (!_syncing) HapticsChanged?.Invoke(on);
                });
            }
            else
            {
                LinkRow(_card, "Keys", RowY(6, 1), IconId.Controls, "Controls", "Every key and controller button", () => Keys.Show());
            }

            _tips = Row(RowY(7, 1), IconId.Candle, "Tips", "First-time cards that explain things", on =>
            {
                if (!_syncing) TipsChanged?.Invoke(on);
            });
            _online = Row(RowY(8, 1), IconId.Globe, "Online", "Boards with other players, cloud save", on =>
            {
                if (!_syncing) OnlineChanged?.Invoke(on);
            });
            ResetRow(RowY(9, 1));
            LinkRow(_card, "BackupRow", RowY(10, 2), IconId.Manor, "Save backup",
                DeviceFiles.Current.Forgets ? "This browser clears it after a week away" : "Take your house to another device", () => Backup.Show());
            // Apart from the ordinary rows, in red: the one that cannot be undone.
            _ui.Chrome.Divider(_card, new Vector2(0.5f, 1f), new Vector2(0, RowY(10, 2) - 80f), 700f, 0.35f);
            ResetAllRow(RowY(11, 2) - 34f);
            _ui.Chrome.Button(_card, "CreditsRow", "CREDITS", new Vector2(0.5f, 0f), new Vector2(-230, 88), new Vector2(440, 112), ButtonKind.Secondary, () =>
            {
                Close();
                CreditsRequested?.Invoke();
            }, IconId.Book);
            _ui.Chrome.Button(_card, "Close", "DONE", new Vector2(0.5f, 0f), new Vector2(230, 88), new Vector2(440, 112), ButtonKind.Secondary, Close, IconId.Check);
            BuildConfirm();
            Music = MusicSheet.Create(_ui, _root);
            Backup = BackupSheet.Create(_ui, _root);
            Languages = LanguageSheet.Create(_ui, _root);
            Keys = ControlsSheet.Create(_ui, _root);
            Languages.Chosen += code =>
            {
                LanguageChosen?.Invoke(code);
                ShowLanguage();
            };
            _resetAll = ResetProgressSheet.Create(_ui, _root, () => FounderName?.Invoke());
            _resetAll.Confirmed += () =>
            {
                CloseNow();
                ProgressReset?.Invoke();
            };
        }

        /// <summary>"Reset all progress": in red, last and apart; it opens the three questions.</summary>
        private void ResetAllRow(float y)
        {
            var row = _ui.Chrome.Panel(_card, "Reset all progress", new Vector2(0.5f, 1f), new Vector2(0, y), new Vector2(RowWidth, RowHeight), PanelStyle.Row);
            _ui.Chrome.Medallion(row, "Icon", new Vector2(0, 0.5f), new Vector2(70, 0), 80, IconId.Skull, Palette.Hex(0x2A1218), UiColors.Danger);
            var label = _ui.Type.Text(row, "Name", "Reset all progress", TextStyle.BodyStrong, new Vector2(0, 0.5f), new Vector2(WordsX - 45f, 21), new Vector2(WordsWidth - 90f, 46), TextAlignmentOptions.Left);
            label.fontSize = 34;
            label.color = UiColors.Danger;
            var hint = _ui.Type.Text(row, "Hint", "A new house, from nothing", TextStyle.Caption, new Vector2(0, 0.5f), new Vector2(WordsX - 45f, -25), new Vector2(WordsWidth - 90f, 42), TextAlignmentOptions.Left);
            hint.fontSize = UiSpace.MinText;
            hint.color = TypeKit.Parchment;
            hint.textWrappingMode = TextWrappingModes.NoWrap;
            hint.overflowMode = TextOverflowModes.Ellipsis;
            _resetAllButton = _ui.Chrome.Button(row, "ResetAll", "ERASE", new Vector2(1, 0.5f), new Vector2(-136, 0), new Vector2(232, 96), ButtonKind.Secondary, AskResetProgress);
            // Red words on a quiet plate: it warns, but it is never the first thing the eye finds.
            _resetAllButton.Label.color = UiColors.Danger;
        }

        /// <summary>Opens the three questions of "Reset all progress"; refused while a descent is on screen.</summary>
        public void AskResetProgress()
        {
            if (ResetAllowed != null && !ResetAllowed())
            {
                _ui.Play(UiCue.Click);
                _ui.Toast("Not in the middle of a descent.", UiColors.Danger);
                return;
            }

            _ui.Play(UiCue.Click);
            _resetAll.Ask();
        }

        /// <summary>"Reset tips": an action, not a switch, so it carries a button and asks before it acts.</summary>
        private void ResetRow(float y)
        {
            var row = _ui.Chrome.Panel(_card, "Reset tips", new Vector2(0.5f, 1f), new Vector2(0, y), new Vector2(RowWidth, RowHeight), PanelStyle.Row);
            _ui.Chrome.Medallion(row, "Icon", new Vector2(0, 0.5f), new Vector2(70, 0), 80, IconId.Reroll, Palette.Hex(0x2C2337), UiColors.Gold);
            var label = _ui.Type.Text(row, "Name", "Reset tips", TextStyle.BodyStrong, new Vector2(0, 0.5f), new Vector2(WordsX - 45f, 21), new Vector2(WordsWidth - 90f, 46), TextAlignmentOptions.Left);
            label.fontSize = 34;
            _resetHint = _ui.Type.Text(row, "Hint", ResetHint, TextStyle.Caption, new Vector2(0, 0.5f), new Vector2(WordsX - 45f, -25), new Vector2(WordsWidth - 90f, 42), TextAlignmentOptions.Left);
            _resetHint.fontSize = UiSpace.MinText;
            _resetHint.color = TypeKit.Parchment;
            _resetHint.textWrappingMode = TextWrappingModes.NoWrap;
            _resetHint.overflowMode = TextOverflowModes.Ellipsis;
            _ui.Chrome.Button(row, "Reset", "RESET", new Vector2(1, 0.5f), new Vector2(-136, 0), new Vector2(232, 96), ButtonKind.Secondary, AskResetTips);
        }

        private void BuildConfirm()
        {
            _confirm = UiKit.Stretch(_root, "Confirm reset");
            _confirmGroup = _confirm.gameObject.AddComponent<CanvasGroup>();
            var scrim = _ui.Chrome.Scrim(_confirm, "Scrim", 0.66f);
            var cancel = scrim.gameObject.AddComponent<Button>();
            cancel.transition = Selectable.Transition.None;
            cancel.onClick.AddListener(CancelReset);

            _confirmPanel = _ui.Chrome.Panel(_confirm, "Card", new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(880, 640));
            var block = _confirmPanel.gameObject.AddComponent<Image>();
            block.color = new Color(0, 0, 0, 0);
            var title = _ui.Type.Text(_confirmPanel, "Title", "RESET ALL TIPS?", TextStyle.Subheading, new Vector2(0.5f, 1f), new Vector2(0, -84), new Vector2(780, 64));
            _ui.Type.Gold(title, glow: false);
            title.characterSpacing = 4f;
            _ui.Chrome.Divider(_confirmPanel, new Vector2(0.5f, 1f), new Vector2(0, -136), 520f, 0.6f);
            _confirmBody = _ui.Type.Text(_confirmPanel, "Body", ConfirmBody, TextStyle.Body, new Vector2(0.5f, 1f), new Vector2(0, -268), new Vector2(760, 220));
            _confirmBody.fontSize = 30;
            _confirmBody.color = TypeKit.Parchment;
            _confirmBody.enableAutoSizing = true;
            _confirmBody.fontSizeMin = 24;
            _confirmBody.fontSizeMax = 30;
            _confirmYes = _ui.Chrome.Button(_confirmPanel, "Yes", "RESET TIPS", new Vector2(0.5f, 0f), new Vector2(0, 212), new Vector2(600, 116), ButtonKind.Primary, ConfirmReset, IconId.Reroll);
            _confirmOnly = _ui.Chrome.Button(_confirmPanel, "Only", "JUST RESET THEM", new Vector2(0.5f, 0f), new Vector2(0, 212), new Vector2(600, 104), ButtonKind.Secondary, () => ConfirmReset(false));
            _ui.Chrome.Button(_confirmPanel, "No", "KEEP THEM", new Vector2(0.5f, 0f), new Vector2(0, 84), new Vector2(600, 104), ButtonKind.Secondary, CancelReset);
            _confirm.gameObject.SetActive(false);
        }

        private const string ConfirmBody =
            "Every first-time card and the opening hints will show again, as if you were seeing them for the first time.\n\nYour family, gold, gear and Codex are not touched.";

        private const string ConfirmBodyTipsOff =
            "Every first-time card and the opening hints will count as unseen again.\n\nTips are switched off, so none of them will show until you turn them on.";

        /// <summary>Asks "Reset all tips?"; nothing changes until <see cref="ConfirmReset"/>. With the tips off it offers to turn them on too.</summary>
        public void AskResetTips()
        {
            _ui.Play(UiCue.Click);
            bool off = _tips != null && !_tips.On;
            _confirmBody.text = off ? ConfirmBodyTipsOff : ConfirmBody;
            _confirmYes.SetLabel(off ? "RESET AND TURN ON" : "RESET TIPS");
            _confirmOnly.gameObject.SetActive(off);
            _confirmPanel.sizeDelta = new Vector2(880, off ? 770 : 640);
            _confirmYes.Rect.anchoredPosition = new Vector2(0, off ? 340 : 212);
            _confirm.gameObject.SetActive(true);
            _confirm.SetAsLastSibling();
            Motion.Fade(_confirmGroup, 0f, 1f, 0.16f);
        }

        /// <summary>True when the open tips question says the tips are off (and offers to turn them on).</summary>
        public bool ConfirmOffersTips => ConfirmOpen && _confirmOnly.gameObject.activeSelf;

        /// <summary>The player said yes: every tip will show again (and, if they were off, the tips are turned on).</summary>
        public void ConfirmReset() => ConfirmReset(true);

        private void ConfirmReset(bool turnOn)
        {
            if (!ConfirmOpen) return;
            bool wasOff = _tips != null && !_tips.On;
            _confirm.gameObject.SetActive(false);
            _resetHint.text = wasOff && !turnOn ? "Done. They wait for the Tips switch." : "Done. Every tip will show again.";
            _ui.Play(UiCue.Reveal);
            TipsReset?.Invoke();
            if (wasOff && turnOn)
            {
                _tips.Set(true);
                TipsChanged?.Invoke(true);
            }
        }

        /// <summary>The "just reset them" answer when the tips are off: they count as unseen and stay off.</summary>
        public void ConfirmResetOnly() => ConfirmReset(false);

        public void CancelReset()
        {
            if (!ConfirmOpen) return;
            _ui.Play(UiCue.Click);
            _confirm.gameObject.SetActive(false);
        }

        private const float LevelWordsWidth = 230f;
        private const float LevelWordsX = 136f + LevelWordsWidth * 0.5f;

        /// <summary>A row with a slider for its right part. With <paramref name="tapped"/> the words on the left open something, in gold and with a chevron.</summary>
        private LevelSlider LevelRow(string name, float y, IconId icon, string title, string hint, Action tapped)
        {
            var row = _ui.Chrome.Panel(_card, name, new Vector2(0.5f, 1f), new Vector2(0, y), new Vector2(RowWidth, RowHeight), PanelStyle.Row);
            _ui.Chrome.Medallion(row, "Icon", new Vector2(0, 0.5f), new Vector2(70, 0), 80, icon, Palette.Hex(0x2C2337), UiColors.Gold);
            var label = _ui.Type.Text(row, "Name", title, TextStyle.BodyStrong, new Vector2(0, 0.5f), new Vector2(LevelWordsX, 21), new Vector2(LevelWordsWidth, 46), TextAlignmentOptions.Left);
            label.fontSize = 34;
            var sub = _ui.Type.Text(row, "Hint", hint, TextStyle.Caption, new Vector2(0, 0.5f), new Vector2(LevelWordsX, -25), new Vector2(LevelWordsWidth, 42), TextAlignmentOptions.Left);
            sub.fontSize = UiSpace.MinText;
            sub.color = tapped != null ? UiColors.Gold : TypeKit.Parchment;
            sub.textWrappingMode = TextWrappingModes.NoWrap;
            if (tapped != null)
            {
                var hit = row.gameObject.AddComponent<Image>();
                hit.color = new Color(0, 0, 0, 0);
                var button = row.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.targetGraphic = hit;
                button.onClick.AddListener(() =>
                {
                    _ui.Play(UiCue.Click);
                    tapped();
                });
                _tracksHint = sub;
                _tracksChevron = _ui.Chrome.Icon(row, "Chevron", IconId.ChevronRight, new Vector2(0, 0.5f), new Vector2(362, -26), 28, UiColors.Gold).rectTransform;
            }

            return LevelSlider.Create(_ui, row, "Slider", new Vector2(1, 0.5f), new Vector2(-264, 0), new Vector2(480, RowHeight), 104f);
        }

        private TextMeshProUGUI _tracksHint;
        private RectTransform _tracksChevron;

        /// <summary>The chevron stands right behind the words it belongs to, whatever the language.</summary>
        private void PlaceChevron()
        {
            _tracksHint.ForceMeshUpdate();
            _tracksChevron.anchoredPosition = new Vector2(136f + Mathf.Min(LevelWordsWidth, _tracksHint.textBounds.size.x) + 22f, -26f);
        }

        /// <summary>A slider moves: both show as on (it unmutes) and the game is heard at the new levels at once.</summary>
        private void Heard()
        {
            ShowLevels(true, _music.Value, _effects.Value);
            LevelsMoving?.Invoke(_music.Value, _effects.Value);
        }

        /// <summary>Shows the two levels and the mute button; muted, the levels wait dimmed where they are.</summary>
        public void ShowLevels(bool soundOn, int music, int effects)
        {
            _soundOn = soundOn;
            _music.Set(music, !soundOn);
            _effects.Set(effects, !soundOn);
            _mute.SetIcon(soundOn ? IconId.SoundOn : IconId.SoundOff);
        }

        /// <summary>The Music slider.</summary>
        public LevelSlider MusicLevel => _music;

        /// <summary>The Effects slider.</summary>
        public LevelSlider EffectsLevel => _effects;

        /// <summary>The round sound button beside the title.</summary>
        public CarvedButton MuteButton => _mute;

        private SwitchView Row(float y, IconId icon, string name, string hint, Action<bool> changed)
        {
            var row = _ui.Chrome.Panel(_card, name, new Vector2(0.5f, 1f), new Vector2(0, y), new Vector2(RowWidth, RowHeight), PanelStyle.Row);
            _ui.Chrome.Medallion(row, "Icon", new Vector2(0, 0.5f), new Vector2(70, 0), 80, icon, Palette.Hex(0x2C2337), UiColors.Gold);
            var label = _ui.Type.Text(row, "Name", name, TextStyle.BodyStrong, new Vector2(0, 0.5f), new Vector2(WordsX, 21), new Vector2(WordsWidth, 46), TextAlignmentOptions.Left);
            label.fontSize = 34;
            var sub = _ui.Type.Text(row, "Hint", hint, TextStyle.Caption, new Vector2(0, 0.5f), new Vector2(WordsX, -25), new Vector2(WordsWidth, 42), TextAlignmentOptions.Left);
            sub.fontSize = UiSpace.MinText;
            sub.color = TypeKit.Parchment;
            sub.textWrappingMode = TextWrappingModes.NoWrap;
            sub.overflowMode = TextOverflowModes.Ellipsis;
            var flip = SwitchView.Create(row, "Switch", new Vector2(1, 0.5f), new Vector2(-94, 0), on =>
            {
                _ui.Play(UiCue.Toggle);
                changed(on);
            });

            // The whole row flips it, not only the switch at its end.
            var hit = row.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            var button = row.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = hit;
            button.onClick.AddListener(flip.Toggle);
            return flip;
        }

        /// <summary>A row that opens something: the same row as the switches, with a chevron where the switch would be.</summary>
        private TextMeshProUGUI LinkRow(RectTransform parent, string name, float y, IconId icon, string title, string hint, Action tapped)
        {
            var row = _ui.Chrome.Panel(parent, name, new Vector2(0.5f, 1f), new Vector2(0, y), new Vector2(RowWidth, RowHeight), PanelStyle.Row);
            var hit = row.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            var button = row.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = hit;
            button.onClick.AddListener(() =>
            {
                _ui.Play(UiCue.Click);
                tapped();
            });
            _ui.Chrome.Medallion(row, "Icon", new Vector2(0, 0.5f), new Vector2(70, 0), 80, icon, Palette.Hex(0x2C2337), UiColors.Gold);
            var label = _ui.Type.Text(row, "Name", title, TextStyle.BodyStrong, new Vector2(0, 0.5f), new Vector2(WordsX, 21), new Vector2(WordsWidth, 46), TextAlignmentOptions.Left);
            label.fontSize = 34;
            var sub = _ui.Type.Text(row, "Hint", hint, TextStyle.Caption, new Vector2(0, 0.5f), new Vector2(WordsX, -25), new Vector2(WordsWidth, 42), TextAlignmentOptions.Left);
            sub.fontSize = UiSpace.MinText;
            sub.color = TypeKit.Parchment;
            sub.textWrappingMode = TextWrappingModes.NoWrap;
            sub.overflowMode = TextOverflowModes.Ellipsis;
            _ui.Chrome.Icon(row, "Chevron", IconId.ChevronRight, new Vector2(1, 0.5f), new Vector2(-90, 0), 56, UiColors.Gold);
            return sub;
        }

        private static string GraphicsHint(GraphicsChoice choice) =>
            choice == GraphicsChoice.High ? "High: real shadows and glow"
            : choice == GraphicsChoice.Light ? "Light: less work for this device"
            : "Auto: what this device runs smoothly";

        private void NextGraphics()
        {
            var next = (GraphicsChoice)(((int)(CurrentGraphics?.Invoke() ?? GraphicsChoice.Auto) + 1) % 3);
            GraphicsChosen?.Invoke(next);
            _graphicsHint.text = GraphicsHint(next);
        }

        private TextMeshProUGUI _languageHint;

        /// <summary>The language list, opened from the Language row over this sheet.</summary>
        public LanguageSheet Languages { get; private set; }

        /// <summary>Opens the language list (the Language row, or a test).</summary>
        public void OpenLanguages() => Languages.Show(CurrentLanguage?.Invoke() ?? Core.Locale.Languages.English);

        /// <summary>The Language row's hint: the chosen language by its own name.</summary>
        private void ShowLanguage()
        {
            string code = LocTables.TextLanguage(CurrentLanguage?.Invoke());
            _languageHint.text = Core.Locale.Languages.Get(code).NativeName;
            PlaceChevron();
        }

        /// <summary>The online switch (tests).</summary>
        public SwitchView OnlineSwitch => _online;

        public void Show(bool soundOn, bool reducedMotion, bool haptics = true, bool tips = true, bool visualCues = false, int music = 100, int effects = 100, bool online = true)
        {
            _syncing = true;
            _online.Set(online, true);
            ShowLevels(soundOn, music, effects);
            _motion.Set(reducedMotion, true);
            if (_haptics != null) _haptics.Set(haptics, true);
            _tips.Set(tips, true);
            _visualCues.Set(visualCues, true);
            _syncing = false;
            _resetHint.text = ResetHint;
            _graphicsHint.text = GraphicsHint(CurrentGraphics?.Invoke() ?? GraphicsChoice.Auto);
            ShowLanguage();
            if (Languages.Open) Languages.Close();
            if (Keys.Open) Keys.Close();
            _confirm.gameObject.SetActive(false);
            if (_resetAll.Open) _resetAll.Cancel();
            FitCard();
            _root.gameObject.SetActive(true);
            SheetOrder.Front(_root, SheetOrder.Layer.Sheet);
            SheetMotion.Arrive(_root, _group, _card);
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

            if (_resetAll.Open)
            {
                _resetAll.Cancel();
                return;
            }

            if (Languages.Open)
            {
                Languages.Close();
                return;
            }

            if (Keys.Open)
            {
                Keys.Close();
                return;
            }

            if (Music.Open)
            {
                Music.Close();
                return;
            }

            if (Backup.Open)
            {
                Backup.Close();
                return;
            }

            _ui.Play(UiCue.Click);
            SheetMotion.Leave(_root, _group, _card);
        }

        /// <summary>The keys and buttons, opened from the Controls row over this sheet.</summary>
        public ControlsSheet Keys { get; private set; }

        /// <summary>The music list, opened from the Music row over this sheet.</summary>
        public MusicSheet Music { get; private set; }

        /// <summary>"Save backup", opened from its row over this sheet.</summary>
        public BackupSheet Backup { get; private set; }

        /// <summary>Closes at once, without the fade (the house is about to change and the Hall behind it to be built again).</summary>
        public void CloseNow()
        {
            Backup.CloseNow(); // on its way out or not: switched off with this page it would still count as open
            _confirm.gameObject.SetActive(false);
            _root.gameObject.SetActive(false);
        }

        /// <summary>A short screen (a phone browser with its toolbars) scales the card down so every row stays on screen.</summary>
        private void FitCard()
        {
            float room = _root.rect.height - 30f;
            float scale = room > 0f ? Mathf.Min(1f, room / (CardHeight + 30f)) : 1f;
            _card.localScale = new Vector3(scale, scale, 1f);
            _cardScale = scale;
        }

        private float _cardScale = 1f;

        /// <summary>The card's scale after fitting the screen (1 when it fits as drawn).</summary>
        public float CardScale => _cardScale;

        /// <summary>The settings card (layout tests).</summary>
        public RectTransform Card => _card;

        /// <summary>The three questions of "Reset all progress".</summary>
        public ResetProgressSheet ResetAll => _resetAll;

        /// <summary>The Tips switch.</summary>
        public SwitchView TipsSwitch => _tips;

        /// <summary>The "Visual sound cues" switch.</summary>
        public SwitchView VisualCuesSwitch => _visualCues;
    }
}
