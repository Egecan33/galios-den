using System;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Locale;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Rules;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// In-run interface. Top: pause, the floor in Cinzel with the biome under
    /// it, the five encounter pips, and gold. Under that the enemy's name and
    /// bar. Bottom: the heir's crest and name, HP, the Focus pips, the two
    /// potions and the class ability when the heir has one. The whole HUD is
    /// its own canvas; numbers update without allocating.
    /// </summary>
    public sealed class HudView : MonoBehaviour
    {
        private const int MaxFocus = 6;
        private const float BarWidth = 460f;

        /// <summary>The smallest thumb target: 122 units are 44 pt on a 390 wide phone.</summary>
        private const float TouchTarget = 122f;

        // The health bar's own fills: dark enough that the ivory number on them reads (4:1 and up).
        private static readonly Color HpHigh = Palette.Hex(0x1F7A3F);
        private static readonly Color HpHalf = Palette.Hex(0x96600F);
        private static readonly Color HpLow = Palette.Hex(0xA8242E);

        /// <summary>The dark strip behind text that floats over the room.</summary>
        private static readonly Color PlateInk = new Color(0.045f, 0.025f, 0.075f, 0.68f);

        private const float NoteTop = -112f;
        private const float NoteWidth = 860f;
        private const float NoteWidthBesideSand = 610f;
        private const float PactListWidth = 840f;
        private const float AbilityHelpWidth = 620f;

        private UiContext _ui;
        private RectTransform _root;

        private TextMeshProUGUI _floor;
        private TextMeshProUGUI _biome;
        private Image[] _pips;
        private RectTransform _pipRow;
        private TextMeshProUGUI _gold;
        private RectTransform _goldIcon;
        private int _shownGold;
        private int _goldFrom;
        private int _goldTo;
        private float _goldT = 1f;

        private RectTransform _enemyPanel;
        private CanvasGroup _enemyGroup;
        private TextMeshProUGUI _enemyName;
        private FillBar _enemyBar;
        private RectTransform _heart;
        private float _heartBeat;
        private TextMeshProUGUI _enemyNote;

        private Medallion _crest;
        private TextMeshProUGUI _heir;
        private FillBar _heroBar;
        private TextMeshProUGUI _heroHp;
        private RectTransform _focusRow;
        private readonly Image[] _focus = new Image[MaxFocus];
        private int _focusMax;
        private int _focusNow = -1;

        private Button _health;
        private TextMeshProUGUI _healthCount;
        private Medallion _healthBadge;
        private bool _healthUsable = true;
        private Button _rage;
        private TextMeshProUGUI _rageCount;
        private Medallion _rageBadge;
        private bool _rageUsable = true;
        private CanvasGroup _healthGroup;
        private CanvasGroup _rageGroup;
        private Image[] _rageCharges;
        private int _lastHealth = -1;
        private int _lastRage = -1;

        private RectTransform _ability;
        private Medallion _abilityMedallion;
        private Image _abilityCharge;
        private TextMeshProUGUI _abilityName;
        private bool _abilityReady;
        private string _abilityShown;
        private RectTransform _abilityHelp;
        private TextMeshProUGUI _abilityHelpName;
        private TextMeshProUGUI _abilityHelpText;
        private bool _abilityRead;

        private RectTransform _hintBox;
        private TextMeshProUGUI _hint;
        private CanvasGroup _hintGroup;

        private RectTransform _trick;
        private Medallion _trickMedallion;
        private TextMeshProUGUI _trickName;
        private string _trickShown;

        private RectTransform _blight;
        private Medallion _blightMedallion;
        private TextMeshProUGUI _blightNumber;
        private TextMeshProUGUI _sand;
        private RectTransform _pactList;
        private CanvasGroup _pactListGroup;
        private TextMeshProUGUI _pactListHead;
        private TextMeshProUGUI _pactListBody;
        private int _sandShown = -2;
        private readonly System.Collections.Generic.List<Plate> _plates = new System.Collections.Generic.List<Plate>(5);
        private RectTransform _satchel;
        private Medallion _satchelMedallion;
        private TextMeshProUGUI _satchelCount;

        public event Action PausePressed;

        /// <summary>The Blight sigil under the pause button (only shown on a pact run).</summary>
        public RectTransform BlightBadge => _blight;

        public string BlightText => _blightNumber.text;

        public bool PactListOpen => _pactList.gameObject.activeSelf;

        public string PactListText => _pactListBody.text;

        public string SandText => _sand.text;

        /// <summary>The Gatekey or Bargain button was tapped (only shown while one applies).</summary>
        public event Action TrickPressed;

        public RectTransform TrickTarget => _trick;
        public event Action HealthPressed;
        public event Action RagePressed;

        /// <summary>The class ability button was tapped (only shown when the heir's class has one).</summary>
        public event Action AbilityPressed;

        /// <summary>The satchel of carried gear was tapped (only shown while the heir carries some).</summary>
        public event Action SatchelPressed;

        /// <summary>Where a dropped item flies to.</summary>
        public RectTransform SatchelTarget => _satchel;

        /// <summary>How many items the satchel says the heir carries.</summary>
        public int SatchelCount { get; private set; }

        public bool SatchelShown => _satchel.gameObject.activeSelf;

        public RectTransform GoldTarget => _goldIcon;
        public RectTransform HealthTarget => (RectTransform)_health.transform;
        public RectTransform RageTarget => (RectTransform)_rage.transform;

        /// <summary>The line on the enemy's rule, under its health bar: up to three lines for a boss in a long language.</summary>
        public TMP_Text EnemyNoteLabel => _enemyNote;
        public RectTransform AbilityTarget => _ability;

        public static HudView Create(UiContext ui, Transform parent)
        {
            var root = UiKit.Stretch(parent, "HUD");
            SafeAreaFitter.Fit(root);
            UiKit.SubCanvas(root, true);
            var hud = root.gameObject.AddComponent<HudView>();
            hud._ui = ui;
            hud._root = root;
            hud.Build();
            return hud;
        }

        private void Build()
        {
            var chrome = _ui.Chrome;
            var type = _ui.Type;
            var top = new Vector2(0.5f, 1f);

            // Top band.
            var topShade = chrome.Sprite(_root, "TopShade", UiArt.Fade, top, new Vector2(0, -230), new Vector2(SafeArea.Across, 460), new Color(0.02f, 0.01f, 0.04f, 0.8f));
            topShade.rectTransform.localScale = new Vector3(1, -1, 1);
            SafeArea.EdgeCap(_root, "TopCap", true, topShade.color);
            var pause = chrome.Button(_root, "Pause", null, new Vector2(0, 1), new Vector2(86, -90), new Vector2(112, 112), ButtonKind.Secondary, () => PausePressed?.Invoke(), IconId.Pause);
            Reach(pause.Button.targetGraphic);

            BuildBlight();

            _floor = type.Text(_root, "Floor", "FLOOR 1", TextStyle.Heading, top, new Vector2(0, -64), new Vector2(500, 64));
            _floor.fontSize = 56;
            _floor.textWrappingMode = TextWrappingModes.NoWrap;
            type.Gold(_floor);
            _biome = type.Text(_root, "Biome", "", TextStyle.LoreItalic, top, new Vector2(0, -118), new Vector2(500, 40));
            _biome.fontSize = 32;
            _biome.color = TypeKit.Parchment;
            _biome.textWrappingMode = TextWrappingModes.NoWrap;

            _pipRow = UiKit.Rect(_root, "Pips", top, new Vector2(0, -162), new Vector2(400, 40));
            _pips = new Image[Balance.FloorSize];
            for (int i = 0; i < _pips.Length; i++)
            {
                _pips[i] = chrome.Sprite(_pipRow, "Pip", UiArt.Diamond, new Vector2(0.5f, 0.5f), new Vector2((i - (_pips.Length - 1) * 0.5f) * 56, 0), new Vector2(26, 26), UiColors.Gold.WithAlpha(0.45f));
            }

            var goldBox = chrome.Panel(_root, "Gold", new Vector2(1, 1), new Vector2(-158, -90), new Vector2(256, 92), PanelStyle.Glass);
            _goldIcon = UiKit.Rect(goldBox, "Coin", new Vector2(0, 0.5f), new Vector2(50, 0), new Vector2(60, 60));
            UiKit.Image(_goldIcon, SpriteFactory.Coin, Color.white);
            _gold = type.Text(goldBox, "Amount", "0", TextStyle.Number, new Vector2(1, 0.5f), new Vector2(-92, 1), new Vector2(150, 70), TextAlignmentOptions.Right);
            _gold.color = UiColors.Gold;
            _gold.textWrappingMode = TextWrappingModes.NoWrap;

            // Carried gear: a satchel under the gold, there once the heir carries something.
            _satchel = UiKit.Rect(_root, "Satchel", new Vector2(1, 1), new Vector2(-90, -204), new Vector2(116, 116));
            var satchelHit = _satchel.gameObject.AddComponent<Image>();
            satchelHit.color = new Color(0, 0, 0, 0);
            var satchelButton = _satchel.gameObject.AddComponent<Button>();
            satchelButton.transition = Selectable.Transition.None;
            satchelButton.targetGraphic = satchelHit;
            Reach(satchelHit);
            satchelButton.onClick.AddListener(() =>
            {
                Motion.Punch((RectTransform)_satchelMedallion.transform, 0.18f, 0.22f);
                SatchelPressed?.Invoke();
            });
            _satchelMedallion = chrome.Medallion(_satchel, "Icon", new Vector2(0.5f, 0.5f), Vector2.zero, 100, IconId.Satchel, Palette.Hex(0x2C2337), UiColors.Gold);
            chrome.Sprite(_satchel, "Badge", UiArt.Disc, new Vector2(1, 0), new Vector2(-22, 24), new Vector2(48, 48), Palette.Hex(0x1A1422));
            chrome.Sprite(_satchel, "BadgeRim", UiArt.Ring, new Vector2(1, 0), new Vector2(-22, 24), new Vector2(50, 50), UiColors.Gold.WithAlpha(0.8f));
            _satchelCount = type.Text(_satchel, "Count", "0", TextStyle.Number, new Vector2(1, 0), new Vector2(-22, 25), new Vector2(60, 44));
            _satchelCount.fontSize = 30;
            _satchelCount.color = UiColors.Ivory;
            _satchelCount.textWrappingMode = TextWrappingModes.NoWrap;
            _satchel.gameObject.SetActive(false);

            // Enemy.
            _enemyPanel = UiKit.Rect(_root, "Enemy", top, new Vector2(0, -282), new Vector2(760, 170));
            _enemyGroup = _enemyPanel.gameObject.AddComponent<CanvasGroup>();
            _enemyGroup.blocksRaycasts = false;
            _enemyName = type.Text(_enemyPanel, "Name", "", TextStyle.Subheading, new Vector2(0.5f, 1), new Vector2(0, -28), new Vector2(760, 56));
            _enemyName.textWrappingMode = TextWrappingModes.NoWrap;
            _enemyName.enableAutoSizing = true;
            _enemyName.fontSizeMin = 28;
            _enemyName.fontSizeMax = 46;
            type.Shaded(_enemyName);
            _enemyBar = FillBar.Create(chrome, _enemyPanel, "Bar", new Vector2(0.5f, 1), new Vector2(0, -84), new Vector2(600, 34), Palette.Miss);
            _enemyNote = type.Text(_enemyPanel, "Note", "", TextStyle.BodyStrong, new Vector2(0.5f, 1), new Vector2(0, NoteTop), new Vector2(NoteWidth, 160), TextAlignmentOptions.Top);
            _enemyNote.rectTransform.pivot = new Vector2(0.5f, 1f); // more lines (an elite's extra trait, a shade's gear) grow downwards
            _enemyNote.fontSize = 32;
            type.Shaded(_enemyNote);
            BackWithPlate(_enemyNote, new Vector2(24, 6));
            _enemyPanel.gameObject.SetActive(false);

            // Bottom band.
            var bottom = new Vector2(0.5f, 0f);
            var bottomShade = chrome.Sprite(_root, "BottomShade", UiArt.Fade, bottom, new Vector2(0, 235), new Vector2(SafeArea.Across, 470), new Color(0.02f, 0.01f, 0.04f, 0.84f));
            SafeArea.EdgeCap(_root, "BottomCap", false, bottomShade.color);

            _crest = chrome.Medallion(_root, "Crest", bottom, new Vector2(-230, 220), 52, IconId.Bloodline, Palette.Cape, UiColors.Ivory);
            _heir = type.Text(_root, "Heir", "", TextStyle.BodyStrong, bottom, new Vector2(30, 218), new Vector2(BarWidth, 40), TextAlignmentOptions.Left);
            _heir.fontSize = 32;
            _heir.textWrappingMode = TextWrappingModes.NoWrap;
            _heir.overflowMode = TextOverflowModes.Ellipsis;
            type.Shaded(_heir);

            _heart = chrome.Sprite(_root, "Heart", SpriteFactory.Heart, bottom, new Vector2(-230, 160), new Vector2(60, 60), Color.white).rectTransform;
            _heroBar = FillBar.Create(chrome, _root, "HeroBar", bottom, new Vector2(30, 160), new Vector2(BarWidth, 46), HpHigh);
            _heroHp = type.Text(_root, "HeroHp", "100 / 100", TextStyle.Number, bottom, new Vector2(30, 161), new Vector2(BarWidth, 46));
            _heroHp.fontSize = 36;
            type.Outlined(_heroHp);

            _focusRow = UiKit.Rect(_root, "Focus", bottom, new Vector2(30, 108), new Vector2(BarWidth, 24));
            var focusIcon = chrome.Icon(_root, "FocusIcon", IconId.Focus, bottom, new Vector2(-230, 108), 36, UiColors.Magic);
            _ = focusIcon;
            for (int i = 0; i < MaxFocus; i++)
            {
                _focus[i] = chrome.Sprite(_focusRow, "Pip", UiArt.Pill, new Vector2(0, 0.5f), Vector2.zero, new Vector2(80, FocusPipHeight), UiColors.Magic, true);
                _focus[i].pixelsPerUnitMultiplier = 64f / FocusPipHeight;
                _focus[i].rectTransform.pivot = new Vector2(0, 0.5f);
                _focus[i].gameObject.AddComponent<VerticalGradient>().Set(Color.white, new Color(0.62f, 0.62f, 0.68f, 1f));
            }

            _focusRow.gameObject.SetActive(false);
            focusIcon.gameObject.SetActive(false);
            _focusIcon = focusIcon;

            _rageCharges = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                _rageCharges[i] = chrome.Sprite(_root, "RageCharge", SpriteFactory.RageFlask, new Vector2(1, 0), new Vector2(-230 + i * 46, 300), new Vector2(40, 40), Color.white);
                _rageCharges[i].gameObject.SetActive(false);
            }

            _health = PotionButton(_root, "HealthPotion", new Vector2(0, 0), new Vector2(150, 148), SpriteFactory.HealthFlask, Palette.Health, () => HealthPressed?.Invoke(), out _healthCount, out _healthGroup, out _healthBadge);
            _rage = PotionButton(_root, "RagePotion", new Vector2(1, 0), new Vector2(-150, 148), SpriteFactory.RageFlask, Palette.Rage, () => RagePressed?.Invoke(), out _rageCount, out _rageGroup, out _rageBadge);

            _ability = UiKit.Rect(_root, "Ability", new Vector2(1, 0), new Vector2(-150, 420), new Vector2(150, 190));
            var abilityHit = _ability.gameObject.AddComponent<Image>();
            abilityHit.color = new Color(0, 0, 0, 0);
            var abilityButton = _ability.gameObject.AddComponent<Button>();
            abilityButton.transition = Selectable.Transition.None;
            abilityButton.targetGraphic = abilityHit;
            abilityButton.onClick.AddListener(() =>
            {
                // The press was a hold to read the ability: it does not use it too.
                if (_abilityRead)
                {
                    _abilityRead = false;
                    return;
                }

                if (!_abilityReady)
                {
                    Motion.Shake((RectTransform)_abilityMedallion.transform, 8f, 0.25f);
                    return;
                }

                Motion.Punch((RectTransform)_abilityMedallion.transform, 0.18f, 0.22f);
                AbilityPressed?.Invoke();
            });
            _abilityCharge = chrome.Sprite(_ability, "Charge", UiArt.RingThick, new Vector2(0.5f, 1f), new Vector2(0, -66), new Vector2(136, 136), UiColors.Magic);
            _abilityCharge.type = Image.Type.Filled;
            _abilityCharge.fillMethod = Image.FillMethod.Radial360;
            _abilityCharge.fillOrigin = (int)Image.Origin360.Top;
            _abilityMedallion = chrome.Medallion(_ability, "Icon", new Vector2(0.5f, 1f), new Vector2(0, -66), 112, IconId.Knight, Palette.Hex(0x2C2337), UiColors.Ivory);
            _abilityName = type.Text(_ability, "Name", "", TextStyle.Label, new Vector2(0.5f, 0f), new Vector2(0, 4), new Vector2(272, 84), TextAlignmentOptions.Top);
            ButtonLabel(_abilityName);
            BuildAbilityHelp(chrome, type);
            _ability.gameObject.SetActive(false);

            // The Gatekey or a boss's bargain, when one applies: left side, opposite the ability.
            _trick = UiKit.Rect(_root, "Trick", new Vector2(0, 0), new Vector2(150, 420), new Vector2(150, 190));
            var trickHit = _trick.gameObject.AddComponent<Image>();
            trickHit.color = new Color(0, 0, 0, 0);
            var trickButton = _trick.gameObject.AddComponent<Button>();
            trickButton.transition = Selectable.Transition.None;
            trickButton.targetGraphic = trickHit;
            trickButton.onClick.AddListener(() =>
            {
                Motion.Punch((RectTransform)_trickMedallion.transform, 0.18f, 0.22f);
                TrickPressed?.Invoke();
            });
            _trickMedallion = chrome.Medallion(_trick, "Icon", new Vector2(0.5f, 1f), new Vector2(0, -66), 112, IconId.Heirloom, Palette.Hex(0x2C2337), UiColors.Gold);
            _trickMedallion.SetGlow(UiColors.Gold, 0.35f);
            _trickName = type.Text(_trick, "Name", "", TextStyle.Label, new Vector2(0.5f, 0f), new Vector2(0, 4), new Vector2(272, 84), TextAlignmentOptions.Top);
            ButtonLabel(_trickName);
            _trick.gameObject.SetActive(false);

            _hintBox = UiKit.Rect(_root, "Hint", top, HintSpot, new Vector2(820, 100));
            _hintGroup = _hintBox.gameObject.AddComponent<CanvasGroup>();
            _hintGroup.blocksRaycasts = false;
            _hint = type.Text(_hintBox, "Text", "", TextStyle.BodyStrong, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820, 100));
            TextPipe.On(_hint).Tied = true;
            _hint.fontSize = 36;
            type.Shaded(_hint);
            BackWithPlate(_hint, new Vector2(28, HintPlate));
        }

        /// <summary>How far the hint's dark plate reaches over and under its letters.</summary>
        private const float HintPlate = 8f;

        /// <summary>The name under a round fight button: up to two lines (the Gatekey's name is long in some languages) on a dark strip.</summary>
        private void ButtonLabel(TextMeshProUGUI label)
        {
            _ui.Type.Fit(label, 32f);
            label.fontSizeMin = 28f; // one German word is wider than its button at 30
            label.characterSpacing = 2f;
            label.color = UiColors.Ivory;
            _ui.Type.Shaded(label);
            BackWithPlate(label, new Vector2(12, 3));
        }

        private Image _focusIcon;

        /// <summary>Focus pip height: thick enough to count on a phone.</summary>
        private const float FocusPipHeight = 24f;

        /// <summary>A pip still to earn: a dark teal slot, solid so the room never shows through it.</summary>
        private static readonly Color FocusEmpty = Palette.Hex(0x173A40);

        private Button PotionButton(RectTransform root, string name, Vector2 anchor, Vector2 position, Sprite icon, Color ring,
            Action onClick, out TextMeshProUGUI count, out CanvasGroup group, out Medallion badge)
        {
            var chrome = _ui.Chrome;
            var rt = UiKit.Rect(root, name, anchor, position, new Vector2(184, 184));
            var hit = rt.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            // The flask dims when it cannot be drunk; the count on its badge never does.
            var art = UiKit.Stretch(rt, "Art");
            group = art.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            chrome.Sprite(art, "Shadow", UiArt.Glow, new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(250, 250), new Color(0, 0, 0, 0.55f));
            chrome.Sprite(art, "Face", UiArt.MedallionFace, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(170, 170), Palette.Hex(0x2C2337));
            chrome.Sprite(art, "Glow", UiArt.Glow, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200, 200), ring.WithAlpha(0.25f));
            chrome.Sprite(art, "Icon", icon, new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(108, 108), Color.white);
            chrome.Sprite(art, "Rim", UiArt.MedallionRim, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(170, 170), Color.white);
            badge = chrome.Medallion(rt, "Badge", new Vector2(1, 1), new Vector2(-34, -34), 72, IconId.Plus, BadgeFace(ring), ring);
            badge.Icon.enabled = false;
            count = _ui.Type.Text(badge.transform, "Count", "0", TextStyle.Number, new Vector2(0.5f, 0.5f), new Vector2(0, 2), new Vector2(66, 66));
            count.fontSize = 42;
            count.color = UiColors.Ivory;
            _ui.Type.Outlined(count);
            var button = rt.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = hit;
            button.onClick.AddListener(() =>
            {
                // It always answers: a flask that cannot be drunk shakes its head and the run says why.
                if (rt == HealthTarget ? _healthUsable : _rageUsable) Motion.Punch(rt, 0.14f, 0.2f);
                else Motion.Shake(rt, 8f, 0.25f);
                onClick();
            });
            return button;
        }

        /// <summary>The count's disc: the potion's colour, deep enough for the ivory number; stone grey when there are none.</summary>
        private static Color BadgeFace(Color potion, bool any = true) => any ? Color.Lerp(potion, Color.black, 0.38f) : Palette.Hex(0x3A3346);

        /// <summary>Widens a small button's touch area to a thumb's width without changing its picture.</summary>
        private static void Reach(Graphic hit)
        {
            var size = hit.rectTransform.sizeDelta;
            float x = Mathf.Max(0f, (TouchTarget - size.x) * 0.5f), y = Mathf.Max(0f, (TouchTarget - size.y) * 0.5f);
            hit.raycastPadding = new Vector4(-x, -y, -x, -y);
        }

        /// <summary>Puts a dark strip behind <paramref name="label"/> that hugs whatever it says, in any language.</summary>
        private void BackWithPlate(TextMeshProUGUI label, Vector2 padding)
        {
            var image = _ui.Chrome.Sprite(label.transform.parent, label.name + "Plate", UiArt.Pill, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, PlateInk, true);
            image.pixelsPerUnitMultiplier = 64f / 48f;
            image.enabled = false;
            image.transform.SetSiblingIndex(label.transform.GetSiblingIndex());
            _plates.Add(new Plate(label, image, padding));
        }

        /// <summary>A label's dark strip. It is measured after the label has drawn itself, never while it does.</summary>
        private sealed class Plate
        {
            private readonly TextMeshProUGUI _label;
            private readonly Image _image;
            private readonly Vector2 _padding;
            private bool _stale = true;

            public Plate(TextMeshProUGUI label, Image image, Vector2 padding)
            {
                _label = label;
                _image = image;
                _padding = padding;
                label.OnPreRenderText += _ => _stale = true;
            }

            public void Refresh()
            {
                if (string.IsNullOrEmpty(_label.text))
                {
                    if (_image.enabled) _image.enabled = false;
                    return;
                }

                if (!_stale || !_label.isActiveAndEnabled) return;
                _stale = false;
                var ink = _label.textBounds;
                bool any = _label.textInfo.characterCount > 0 && ink.size.x > 1f && ink.size.x < 4000f;
                _image.enabled = any;
                if (!any) return;
                var rt = _image.rectTransform;
                rt.localPosition = _label.rectTransform.localPosition + new Vector3(ink.center.x, ink.center.y, 0f);
                rt.sizeDelta = new Vector2(ink.size.x, Mathf.Max(ink.size.y, _label.fontSize * 1.2f)) + _padding * 2f;
            }
        }

        // ---------- Hooks the combat presenter calls ----------

        public void SetFloor(int floor, int slot, bool bossFloor, string themeName)
        {
            _floor.text = "FLOOR " + floor;
            _biome.text = themeName ?? string.Empty;
            PaintPips(slot, bossFloor);
        }

        /// <summary>A mode without floors (the Gauntlet): the number of this fight, and how far it is to the next, harder five.</summary>
        public void SetFight(int fight, string modeName)
        {
            _floor.text = "FIGHT " + fight;
            _biome.text = modeName ?? string.Empty;
            PaintPips((Mathf.Max(1, fight) - 1) % _pips.Length + 1, false);
        }

        private void PaintPips(int slot, bool bossFloor)
        {
            for (int i = 0; i < _pips.Length; i++)
            {
                int number = i + 1;
                bool boss = bossFloor && number == _pips.Length;
                var pip = _pips[i];
                pip.sprite = boss ? UiArt.Icon(IconId.Skull) : UiArt.Diamond;
                pip.color = number < slot ? UiColors.Gold
                    : number == slot ? UiColors.Ivory
                    : boss ? UiColors.Danger : UiColors.Gold.WithAlpha(0.45f);
                float size = number == slot ? 38 : boss ? 40 : number < slot ? 26 : 20;
                pip.rectTransform.sizeDelta = new Vector2(size, size);
            }

            if (slot >= 1 && slot <= _pips.Length) Motion.Scale(_pips[slot - 1].rectTransform, 1.8f, 1f, 0.35f, Ease.OutBack);
        }

        public void SetGold(int gold, bool animate)
        {
            if (!animate || !isActiveAndEnabled)
            {
                _shownGold = gold;
                _goldTo = gold;
                _goldT = 1f;
                _gold.SetText("{0}", gold);
                return;
            }

            _goldFrom = _shownGold;
            _goldTo = gold;
            _goldT = 0f;
        }

        /// <summary>
        /// How many pieces of gear the heir carries. The satchel hides while
        /// there are none; <paramref name="tint"/> lights it for a moment in
        /// the colour of what just went in.
        /// </summary>
        public void SetSatchel(int count, bool bump, Color? tint = null)
        {
            SatchelCount = count;
            ShowSatchel(count > 0);
            _satchelCount.SetText("{0}", count);
            if (!bump || count <= 0) return;
            Motion.Punch(_satchel, 0.22f, 0.28f);
            if (tint.HasValue)
            {
                _satchelMedallion.SetGlow(tint.Value, 0.9f);
                Motion.TintTo(_satchelMedallion.Glow, tint.Value.WithAlpha(0f), 0.9f, Ease.OutCubic, 0.25f);
            }
        }

        /// <summary>Brings the satchel in before its count changes, so a dropped item has somewhere to fly to.</summary>
        public void ShowSatchel(bool show = true)
        {
            if (_satchel.gameObject.activeSelf == show) return;
            _satchel.gameObject.SetActive(show);
            if (show) Motion.Scale(_satchel, 0.6f, 1f, 0.3f, Ease.OutBack);
        }

        /// <summary>The line under the enemy's bar: its trait and tell, and what a shade's body holds (rich text).</summary>
        public string EnemyNote => _enemyNote.text;

        public void ShowEnemy(Enemy enemy, string note)
        {
            _enemyPanel.gameObject.SetActive(true);
            _enemyName.text = enemy.IsBoss ? enemy.Name.ToUpperInvariant() : enemy.Name;
            if (enemy.IsBoss)
            {
                _ui.Type.Gold(_enemyName);
                MagicText.On(_enemyName).SpellIn(0.04f, true, 6f, 0.26f);
            }
            else
            {
                _ui.Type.Solid(_enemyName, TypeKit.Ivory);
                _ui.Type.Shaded(_enemyName);
            }

            _enemyBar.FillColor = enemy.IsBoss ? Palette.GalioGlow : Palette.Miss;
            _enemyBar.Set(1, instant: true);
            _enemyBar.gameObject.SetActive(!HideEnemyHealth);
            _enemyNote.rectTransform.anchoredPosition = new Vector2(0f, HideEnemyHealth ? NoteTop + 42f : NoteTop);
            _enemyNote.rectTransform.sizeDelta = new Vector2(_sand.gameObject.activeSelf ? NoteWidthBesideSand : NoteWidth, 160);
            _enemyNote.text = note ?? string.Empty;
            float noteTop = -(_enemyPanel.anchoredPosition.y + _enemyPanel.sizeDelta.y * 0.5f + _enemyNote.rectTransform.anchoredPosition.y);
            _enemyFoot = noteTop + (_enemyNote.text.Length > 0 ? TextPipe.Preferred(_enemyNote, _enemyNote.text, _enemyNote.rectTransform.sizeDelta.x).y + 6f : 0f);
            Motion.Fade(_enemyGroup, 0f, 1f, 0.2f);
            Motion.Scale(_enemyPanel, 0.7f, 1f, 0.32f, Ease.OutBack);
        }

        public void SetEnemyHp(int hp, int max) => _enemyBar.Set(max <= 0 ? 0 : hp / (float)max);

        public void HideEnemy() => _enemyPanel.gameObject.SetActive(false);

        /// <summary>A Squeamish heir does not look at the enemy's wounds: no bar over it.</summary>
        public bool HideEnemyHealth { get; set; }

        /// <summary>An Optimist's bar always looks full; only the heart beside it tells.</summary>
        public bool AlwaysLooksFull { get; set; }

        /// <summary>Beats a second of the heart beside the bar: none above half health, faster in the last quarter.</summary>
        public float HeartRate => _heartRate;

        private float _heartRate;

        /// <summary>The health the bar shows now (tests read it).</summary>
        public int ShownHp { get; private set; }

        public void SetHero(int hp, int max)
        {
            float real = max <= 0 ? 0 : hp / (float)max;
            _heartRate = real > 0.5f || real <= 0f ? 0f : real > 0.25f ? 1.1f : 1.9f;
            if (AlwaysLooksFull) hp = max;
            ShownHp = hp;
            float f = max <= 0 ? 0 : hp / (float)max;
            _heroBar.Set(f);
            _heroBar.FillColor = f > 0.5f ? HpHigh : f > 0.25f ? HpHalf : HpLow;
            _heroHp.SetText("{0} / {1}", hp, max);
        }

        public void SetPotions(int health, int rage, int charges, bool healthUsable)
        {
            if (health != _lastHealth)
            {
                if (_lastHealth >= 0) Motion.Punch(_healthCount.rectTransform, 0.3f, 0.2f);
                _lastHealth = health;
                _healthCount.SetText("{0}", health);
                _healthBadge.Face.color = BadgeFace(Palette.Health, health > 0);
            }

            if (rage != _lastRage)
            {
                if (_lastRage >= 0) Motion.Punch(_rageCount.rectTransform, 0.3f, 0.2f);
                _lastRage = rage;
                _rageCount.SetText("{0}", rage);
                _rageBadge.Face.color = BadgeFace(Palette.Rage, rage > 0);
            }

            _healthUsable = health > 0 && healthUsable;
            _healthGroup.alpha = _healthUsable ? 1f : health > 0 ? 0.7f : 0.45f;
            _rageUsable = rage > 0;
            _rageGroup.alpha = _rageUsable ? 1f : 0.45f;
            for (int i = 0; i < _rageCharges.Length; i++)
            {
                _rageCharges[i].gameObject.SetActive(i < Mathf.Min(charges, _rageCharges.Length));
            }
        }

        /// <summary>The fight hint's spot under the enemy bar, and the one above the hero's bars for event rooms:
        /// a room's verb pill and instruction take the whole top of a short screen, its foot stays free.</summary>
        private static readonly Vector2 HintSpot = new Vector2(0, -432);
        private static readonly Vector2 HintSpotRoom = new Vector2(0, 294);

        /// <summary>How far under the top edge the enemy's name, bar and trait line reach now, in canvas units; 0 while there is no enemy.</summary>
        public float EnemyFoot => _enemyPanel.gameObject.activeSelf ? _enemyFoot : 0f;

        private float _enemyFoot;

        /// <summary>How far under the top edge the fight hint's plate reaches now, in canvas units; 0 while there is none up there.</summary>
        public float HintFoot { get; private set; }

        public void Hint(string text) => Hint(text, false);

        /// <summary><paramref name="high"/>: the event room's spot.</summary>
        public void Hint(string text, bool high)
        {
            _hintBox.anchorMin = _hintBox.anchorMax = new Vector2(0.5f, high ? 0f : 1f);
            _hintBox.anchoredPosition = high ? HintSpotRoom : HintSpot;
            _hint.fontSize = high ? 32 : 36;
            bool had = _hint.text.Length > 0;
            _hint.text = text ?? string.Empty;
            if (!had && _hint.text.Length > 0) Motion.Fade(_hintGroup, 0f, 1f, 0.25f);
            HintFoot = high || _hint.text.Length == 0 ? 0f : -HintSpot.y + TextPipe.Preferred(_hint, _hint.text, _hint.rectTransform.sizeDelta.x).y * 0.5f + HintPlate;
        }

        public void Bump(RectTransform target) => Motion.Punch(target, 0.2f, 0.25f);

        // ---------- New hooks for the rebuilt turn loop ----------

        /// <summary>The Blight sigil (tap: the sworn conditions), its number, and the floor's sand under it.</summary>
        private void BuildBlight()
        {
            var chrome = _ui.Chrome;
            var corner = new Vector2(0, 1);
            _blight = UiKit.Rect(_root, "Blight", corner, new Vector2(86, -222), new Vector2(112, 132));
            var hit = UiKit.Image(_blight, null, new Color(0, 0, 0, 0), false, true);
            var button = hit.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(TogglePactList);
            Reach(hit);
            _blightMedallion = chrome.Medallion(_blight, "Sigil", new Vector2(0.5f, 1f), new Vector2(0, -46), 92, IconId.Blight, PactArt.Face, PactArt.Blight);
            _blightNumber = _ui.Type.Text(_blight, "Number", "0", TextStyle.Number, new Vector2(0.5f, 0f), new Vector2(0, 22), new Vector2(112, 40));
            _blightNumber.fontSize = 32;
            _sand = _ui.Type.Text(_root, "Sand", "", TextStyle.Label, corner, new Vector2(128, -334), new Vector2(212, 80), TextAlignmentOptions.TopLeft);
            _ui.Type.Fit(_sand, 30f);
            _sand.fontSizeMin = 26f;
            _sand.characterSpacing = 0f;
            _sand.color = TypeKit.Ivory;
            _ui.Type.Shaded(_sand);
            BackWithPlate(_sand, new Vector2(14, 3));

            _pactList = chrome.Panel(_root, "PactList", corner, new Vector2(620, -240), new Vector2(PactListWidth, 420), PanelStyle.Card);
            _pactListGroup = _pactList.gameObject.AddComponent<CanvasGroup>();
            var close = UiKit.Image(UiKit.Stretch(_pactList, "Tap"), null, new Color(0, 0, 0, 0), false, true).gameObject.AddComponent<Button>();
            close.transition = Selectable.Transition.None;
            close.onClick.AddListener(TogglePactList);
            _pactListHead = _ui.Type.Text(_pactList, "Head", "THE PACT YOU SWORE", TextStyle.Label, new Vector2(0.5f, 1f), new Vector2(0, -44), new Vector2(PactListWidth - 80, 40));
            _pactListHead.color = PactArt.Blight;
            _pactListBody = _ui.Type.Text(_pactList, "Body", "", TextStyle.Caption, new Vector2(0.5f, 1f), new Vector2(0, -230), new Vector2(PactListWidth - 80, 340), TextAlignmentOptions.TopLeft);
            _pactListBody.color = TypeKit.Ivory;
            _pactList.gameObject.SetActive(false);
            _blight.gameObject.SetActive(false);
            _sand.gameObject.SetActive(false);
        }

        /// <summary>Shows the run's pact: the sigil and its Blight; an empty pact hides both.</summary>
        public void SetPact(Pact pact)
        {
            bool sworn = pact != null && !pact.IsEmpty;
            _blight.gameObject.SetActive(sworn);
            _pactList.gameObject.SetActive(false);
            if (!sworn)
            {
                SetSand(null);
                return;
            }

            int blight = pact.Blight;
            var ink = PactArt.BlightColor(blight);
            _blightMedallion.Set(IconId.Blight, PactArt.Face, ink);
            _blightMedallion.SetGlow(ink, 0.3f);
            _blightNumber.text = blight.ToString();
            _blightNumber.color = ink;
            _pactListBody.text = PactArt.SwornLines(pact);
            Motion.Scale(_blight, 0.6f, 1f, 0.35f, Ease.OutBack, 0.2f);
        }

        /// <summary>Sands of the Floor: seconds left on this floor, null when the pact has no sand.</summary>
        public void SetSand(double? left)
        {
            _sand.gameObject.SetActive(left.HasValue);
            if (!left.HasValue)
            {
                _sandShown = -2;
                return;
            }

            int seconds = Mathf.CeilToInt((float)left.Value);
            if (seconds == _sandShown) return;
            bool ranOut = seconds <= 0;
            if (ranOut && _sandShown != 0) Motion.Shake(_sand.rectTransform, 8f, 0.3f);
            _sandShown = Mathf.Max(0, seconds);
            _sand.text = ranOut ? "SAND RAN OUT" : $"SAND {seconds / 60}:{seconds % 60:00}";
            _sand.color = ranOut ? UiColors.Danger : seconds <= 15 ? UiColors.Gold : TypeKit.Ivory;
        }

        /// <summary>Opens or closes the list of sworn conditions beside the sigil (nothing without a pact).</summary>
        public void TogglePactList()
        {
            if (!_blight.gameObject.activeSelf) return;
            bool open = !_pactList.gameObject.activeSelf;
            _ui.Play(UiCue.Click);
            _pactList.gameObject.SetActive(open);
            if (!open) return;

            // As tall as its words need at a size that reads, over everything else on the HUD.
            _pactList.SetAsLastSibling();
            float words = TextPipe.Preferred(_pactListBody, _pactListBody.text, PactListWidth - 80f, 4000f).y;
            _pactListBody.rectTransform.sizeDelta = new Vector2(PactListWidth - 80f, words);
            _pactListBody.rectTransform.anchoredPosition = new Vector2(0f, -78f - words * 0.5f);
            _pactList.sizeDelta = new Vector2(PactListWidth, words + 116f);
            _pactList.anchoredPosition = new Vector2(620f, -170f - (words + 116f) * 0.5f);
            Motion.PopIn(_pactList, _pactListGroup);
        }

        /// <summary>Shows the heir leading this run: name and crest above the HP bar.</summary>
        public void SetHeir(Heir heir)
        {
            if (heir == null)
            {
                _heir.text = string.Empty;
                _crest.gameObject.SetActive(false);
                return;
            }

            _crest.gameObject.SetActive(true);
            var crest = HeroLooks.Crest(heir.Look);
            _crest.Set(Lexicon.ClassIcon(heir.Class), Color.Lerp(crest, Color.black, 0.2f), UiColors.Ivory);
            _heir.text = heir.Title;
        }

        /// <summary>Focus pips under the HP bar; max 0 hides them.</summary>
        public void SetFocus(int focus, int max)
        {
            max = Mathf.Clamp(max, 0, MaxFocus);
            bool show = max > 0;
            if (_focusRow.gameObject.activeSelf != show)
            {
                _focusRow.gameObject.SetActive(show);
                _focusIcon.gameObject.SetActive(show);
            }

            if (!show) return;
            if (max != _focusMax)
            {
                _focusMax = max;
                float gap = 8f;
                float width = (BarWidth - gap * (max - 1)) / max;
                for (int i = 0; i < MaxFocus; i++)
                {
                    var pip = _focus[i];
                    pip.gameObject.SetActive(i < max);
                    pip.rectTransform.anchoredPosition = new Vector2(i * (width + gap), 0);
                    pip.rectTransform.sizeDelta = new Vector2(width, FocusPipHeight);
                }
            }

            for (int i = 0; i < max; i++)
            {
                bool lit = i < focus;
                _focus[i].color = lit ? UiColors.Magic : FocusEmpty;
                if (lit && i >= _focusNow && _focusNow >= 0) Motion.ScaleXY(_focus[i].rectTransform, new Vector2(1f, 1.8f), Vector2.one, 0.3f, Ease.OutBack);
            }

            _focusNow = focus;
        }

        /// <summary>
        /// Holding the ability button reads it: a small panel beside the button with its name and what it does,
        /// gone when the finger lifts (and that press does not use the ability).
        /// </summary>
        private void BuildAbilityHelp(Chrome chrome, TypeKit type)
        {
            _abilityHelp = chrome.Panel(_ability, "Help", new Vector2(0f, 1f), new Vector2(-AbilityHelpWidth * 0.5f - 20f, -60f), new Vector2(AbilityHelpWidth, 236f), PanelStyle.Card);
            _abilityHelpName = type.Text(_abilityHelp, "Name", "", TextStyle.Label, new Vector2(0.5f, 1f), new Vector2(0, -42f), new Vector2(AbilityHelpWidth - 64f, 40f));
            type.Fit(_abilityHelpName, 32f);
            _abilityHelpName.textWrappingMode = TextWrappingModes.NoWrap;
            _abilityHelpName.characterSpacing = 3f;
            _abilityHelpName.color = UiColors.Gold;
            _abilityHelpText = type.Text(_abilityHelp, "Text", "", TextStyle.Caption, new Vector2(0.5f, 1f), new Vector2(0, -136f), new Vector2(AbilityHelpWidth - 64f, 160f));
            _abilityHelpText.color = TypeKit.Ivory;
            _abilityHelp.gameObject.SetActive(false);

            var hold = _ability.gameObject.AddComponent<ResetProgressSheet.HoldSensor>();
            hold.Seconds = 0.35f;
            hold.Progressed += progress =>
            {
                if (progress <= 0f) _abilityHelp.gameObject.SetActive(false); // let go
                else if (!_abilityHelp.gameObject.activeSelf) _abilityRead = false; // a new press
            };
            hold.Completed += () =>
            {
                if (string.IsNullOrEmpty(_abilityHelpText.text)) return;
                _abilityRead = true;
                float words = TextPipe.Preferred(_abilityHelpText, _abilityHelpText.text, AbilityHelpWidth - 64f, 2000f).y;
                _abilityHelpText.rectTransform.sizeDelta = new Vector2(AbilityHelpWidth - 64f, words);
                _abilityHelpText.rectTransform.anchoredPosition = new Vector2(0f, -72f - words * 0.5f);
                _abilityHelp.sizeDelta = new Vector2(AbilityHelpWidth, words + 104f);
                _abilityHelp.gameObject.SetActive(true);
                Motion.Punch(_abilityHelp, 0.06f, 0.18f);
            };
        }

        /// <summary>True while the held ability button shows what the ability does (tests read it).</summary>
        public bool AbilityHelpShown => _abilityHelp != null && _abilityHelp.gameObject.activeInHierarchy;

        /// <summary>
        /// The class ability button: hidden when <paramref name="name"/> is null.
        /// <paramref name="charge"/> fills the ring (1 = ready). <paramref name="ability"/> picks its mark
        /// and <paramref name="help"/> is what holding the button reads.
        /// </summary>
        public void SetAbility(HeroClassId? heroClass, string name, float charge, AbilityId ability = AbilityId.None, string help = null)
        {
            bool show = heroClass.HasValue && !string.IsNullOrEmpty(name);
            if (_ability.gameObject.activeSelf != show) _ability.gameObject.SetActive(show);
            if (!show)
            {
                _abilityHelp.gameObject.SetActive(false);
                return;
            }

            charge = Mathf.Clamp01(charge);
            bool ready = charge >= 0.999f;
            // (TextMeshPro skips a text that has not changed.)
            _abilityHelpText.text = help ?? string.Empty;
            _abilityHelpName.text = Loc.Join(" · ", new[] { name.ToUpperInvariant(), ready ? "READY" : "NEEDS FOCUS" });
            var mark = ability != AbilityId.None ? CodexShelves.AbilityIcon(ability) : Lexicon.ClassIcon(heroClass.Value);
            _abilityMedallion.Set(mark, ready ? Lexicon.ClassColor(heroClass.Value) : Palette.Hex(0x2C2337), ready ? UiColors.Ivory : UiColors.Ivory.WithAlpha(0.5f));
            _abilityMedallion.SetGlow(UiColors.Magic, ready ? 0.45f : 0f);
            _abilityCharge.fillAmount = charge;
            // Ready reads from the label too: gold when the ability can be used, ivory while it charges (its icon is dim then).
            _abilityName.color = ready ? UiColors.Gold : UiColors.Ivory;
            if (!ReferenceEquals(_abilityShown, name))
            {
                _abilityShown = name;
                _abilityName.text = name.ToUpperInvariant();
            }

            if (ready && !_abilityReady) Motion.Scale((RectTransform)_abilityMedallion.transform, 1.3f, 1f, 0.35f, Ease.OutBack);
            _abilityReady = ready;
        }

        public bool AbilityReady => _abilityReady;

        /// <summary>
        /// The Gatekey or Bargain button: <paramref name="label"/> null hides it.
        /// <paramref name="bargain"/> picks the coin over the key.
        /// </summary>
        public void SetTrick(string label, bool bargain)
        {
            bool show = !string.IsNullOrEmpty(label);
            if (_trick.gameObject.activeSelf != show)
            {
                _trick.gameObject.SetActive(show);
                if (show) Motion.Scale((RectTransform)_trickMedallion.transform, 0.6f, 1f, 0.3f, Ease.OutBack);
            }

            if (!show || label == _trickShown) return;
            _trickShown = label;
            _trickName.text = label;
            _trickMedallion.Set(bargain ? IconId.Coin : IconId.Heirloom, Palette.Hex(0x2C2337), UiColors.Gold);
        }

        public bool TrickShown => _trick.gameObject.activeSelf;

        private void LateUpdate()
        {
            for (int i = 0; i < _plates.Count; i++) _plates[i].Refresh();
        }

        /// <summary>Two soft knocks and a rest, as a heart does; still while the heir is well.</summary>
        private void BeatHeart()
        {
            if (_heartRate <= 0f && _heartBeat <= 0f) return;
            _heartBeat += Time.deltaTime * Mathf.Max(_heartRate, 1f);
            if (_heartBeat >= 1f) _heartBeat = _heartRate > 0f ? _heartBeat - 1f : 0f;
            float first = Mathf.Clamp01(1f - Mathf.Abs(_heartBeat - 0.12f) / 0.12f);
            float second = Mathf.Clamp01(1f - Mathf.Abs(_heartBeat - 0.36f) / 0.12f);
            float s = 1f + 0.2f * first + 0.13f * second;
            _heart.localScale = new Vector3(s, s, 1f);
        }

        private void Update()
        {
            BeatHeart();
            if (_goldT < 1f)
            {
                _goldT = Mathf.Min(1f, _goldT + Time.unscaledDeltaTime / 0.35f);
                int value = Mathf.RoundToInt(Mathf.Lerp(_goldFrom, _goldTo, Eases.Apply(Ease.OutCubic, _goldT)));
                if (value != _shownGold)
                {
                    _shownGold = value;
                    _gold.SetText("{0}", value);
                }

                float s = 1f + 0.25f * Mathf.Sin(_goldT * Mathf.PI);
                _goldIcon.localScale = new Vector3(s, s, 1f);
            }
        }
    }
}
