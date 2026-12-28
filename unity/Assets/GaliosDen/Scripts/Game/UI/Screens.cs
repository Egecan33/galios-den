using System;
using System.Collections;
using GaliosDen.Core.Locale;
using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using GaliosDen.Game.Challenges;
using GaliosDen.Game.Flow;
using GaliosDen.Game.Gestures;
using GaliosDen.Game.Platform;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>Shared behaviour for full-screen menus: fade and pop in, hide instantly.</summary>
    public abstract class ScreenView : MonoBehaviour
    {
        protected UiContext Ui;
        protected RectTransform Root;
        private CanvasGroup _group;

        protected void Init(UiContext ui, RectTransform root)
        {
            Ui = ui;
            Root = root;
            SafeAreaFitter.Fit(root);
            UiKit.SubCanvas(root, true);
            _group = root.gameObject.AddComponent<CanvasGroup>();
            root.gameObject.SetActive(false);
        }

        public bool Visible => Root.gameObject.activeSelf;

        public virtual void Show()
        {
            Root.gameObject.SetActive(true);
            Motion.Fade(_group, 0f, 1f, 0.22f);
            Motion.Scale(Root, 0.94f, 1f, 0.32f, Ease.OutBack);
        }

        public void Hide() => Root.gameObject.SetActive(false);
    }

    /// <summary>
    /// Between floors: the floor cleared, what the heir carries, what waits
    /// below, and the push-your-luck choice between DESCEND and ESCAPE.
    /// </summary>
    public sealed class GateView : ScreenView
    {
        private TextMeshProUGUI _title;
        private TextMeshProUGUI _carry;
        private TextMeshProUGUI _warning;
        private CarvedButton _descend;
        private CarvedButton _escape;
        private RectTransform _panel;
        private SceneStage _picture;
        private string _pictureOf;
        private int _floor;
        private Color? _eyes;

        /// <summary>The words' own height; the picture stands on top of it.</summary>
        private const float WordsHeight = 780f, PictureHeight = 400f, PictureTop = 20f;

        /// <summary>The panel's foot over the screen's.</summary>
        private const float Foot = 160f;

        public event Action Descend;
        public event Action Escape;

        /// <summary>True while ESCAPE is shown shut: a den event sealed this floor's gate.</summary>
        public bool EscapeShut => _escape.Locked;

        /// <summary>Presses ESCAPE the way a tap does (a shut gate refuses and says why).</summary>
        public void PressEscape() => _escape.Press();

        public static GateView Create(UiContext ui, Transform parent)
        {
            var root = UiKit.Stretch(parent, "Gate");
            var view = root.gameObject.AddComponent<GateView>();
            view.Init(ui, root);
            view.Build();
            return view;
        }

        private void Build()
        {
            Ui.Chrome.Scrim(Root, "Scrim", 0.35f);
            const float height = WordsHeight + PictureHeight;
            _panel = Ui.Chrome.Panel(Root, "Panel", new Vector2(0.5f, 0), new Vector2(0, Foot + height * 0.5f), new Vector2(960, height));
            _picture = SceneStage.Create(_panel, "Picture", new Vector2(0.5f, 1f), new Vector2(0f, -(PictureTop + PictureHeight * 0.5f)), new Vector2(920f, PictureHeight));
            Chrome.SetIn(_picture.Rect, UiColors.ObsidianTop);
            const float top = PictureHeight - 20f;
            _title = Ui.Type.Text(_panel, "Title", "", TextStyle.Heading, new Vector2(0.5f, 1), new Vector2(0, -92 - top), new Vector2(880, 90));
            _title.textWrappingMode = TextWrappingModes.NoWrap;
            _title.enableAutoSizing = true;
            _title.fontSizeMin = 40;
            _title.fontSizeMax = 66;
            Ui.Type.Gold(_title);
            Ui.Chrome.Divider(_panel, new Vector2(0.5f, 1), new Vector2(0, -160 - top), 640f, 0.6f);
            _carry = Ui.Type.Text(_panel, "Carry", "", TextStyle.Body, new Vector2(0.5f, 1), new Vector2(0, -214 - top), new Vector2(860, 60));
            TextPipe.On(_carry).Tied = true;
            _carry.color = TypeKit.Ivory;
            _warning = Ui.Type.Text(_panel, "Warning", "", TextStyle.LoreItalic, new Vector2(0.5f, 1), new Vector2(0, -296 - top), new Vector2(900, 118));
            TextPipe.On(_warning).Tied = true;
            _warning.enableAutoSizing = true;
            _warning.fontSizeMin = UiSpace.MinText;
            _warning.fontSizeMax = _warning.fontSize;
            _warning.color = TypeKit.Parchment;
            _descend = Ui.Chrome.Button(_panel, "Descend", "DESCEND", new Vector2(0.5f, 0), new Vector2(0, 300), new Vector2(820, 140), ButtonKind.Primary, () => Descend?.Invoke(), IconId.Descend);
            _escape = Ui.Chrome.Button(_panel, "Escape", "ESCAPE", new Vector2(0.5f, 0), new Vector2(0, 130), new Vector2(820, 120), ButtonKind.Secondary, () => Escape?.Invoke(), IconId.Escape);
            _escape.LockedTap += reason => Ui.Deny(reason);
        }

        /// <summary>
        /// The pact at the gate: the Gate's Toll shows what an escape leaves
        /// behind, and the Sealed Gate locks ESCAPE for the floor after a boss.
        /// </summary>
        public void SetPact(int toll, bool sealedGate)
        {
            if (sealedGate)
            {
                _escape.SetLabel("THE PACT SEALS THE GATE");
                Paint(true);
                _escape.SetLocked("Sealed Gate: clear one more floor before you can escape.");
                _warning.text += "\n<color=#" + UiColors.HexOf(UiColors.Danger) + ">The pact seals the gate after a boss.</color>";
                return;
            }

            if (toll <= 0) return;
            string carry = _escape.Label.text.Replace("ESCAPE WITH ", string.Empty);
            if (int.TryParse(carry, out int gold)) _escape.SetLabel($"ESCAPE WITH {gold - toll}");
            _warning.text += $"\nThe gate's toll: {toll} gold stays here.";
        }

        public CarvedButton EscapeButton => _escape;
        /// <summary>What the gate says the heir carries (rich text; tests read it).</summary>
        public string CarryText => _carry.text;

        /// <summary>What the gate warns about below (rich text; tests read it).</summary>
        public string WarningText => _warning.text;

        /// <param name="nextBoss">The boss waiting on the next floor, or null.</param>
        /// <param name="gear">How many pieces of found gear the heir carries: kept by escaping, lost by falling.</param>
        /// <param name="gateShut">A den event shut this floor's gate: ESCAPE is shown locked and cannot be taken.</param>
        public void Show(int floor, int gold, int hp, int maxHp, string nextBoss, int servants, int gear = 0, bool gateShut = false)
        {
            _title.text = $"FLOOR {floor} CLEARED";
            string goldHex = UiColors.HexOf(UiColors.Gold);
            string heal = UiColors.HexOf(UiColors.Heal);
            string magic = UiColors.HexOf(UiColors.Magic);
            _carry.text = gear > 0
                ? Loc.Format("You carry <color=#{ink}>{0} gold</color>, <color=#{ink2}>{1} gear</color> and <color=#{ink3}>{2}/{3} HP</color>",
                    ("ink", goldHex), ("ink2", magic), ("ink3", heal), ("0", gold), ("1", gear), ("2", hp), ("3", maxHp))
                : Loc.Format("You carry <color=#{ink}>{0} gold</color> and <color=#{ink3}>{1}/{2} HP</color>", ("ink", goldHex), ("ink3", heal), ("0", gold), ("1", hp), ("2", maxHp));
            string danger = UiColors.HexOf(UiColors.Danger);
            string stake = gear > 0 ? "Fall, and the gold and the gear you found are lost." : "Fall, and the gold is lost.";
            _warning.text = nextBoss != null
                ? $"<color=#{danger}>{nextBoss} guards floor {floor + 1}.</color>" + (servants > 0 ? $" {servants} servant{(servants > 1 ? "s" : "")} fed it." : "") + "\n" + stake
                : $"Floor {floor + 1} waits below.\n" + stake;
            if (gateShut) _warning.text = _warning.text.Replace(stake, $"<color=#{danger}>The gate is shut: the only way is down.</color>");
            // Shown before the labels change: a button built while hidden measures its icon on enable.
            Show();
            _descend.SetLabel($"DESCEND TO FLOOR {floor + 1}");
            _escape.SetLabel(gateShut ? "THE GATE IS SHUT" : $"ESCAPE WITH {gold}");
            _escape.SetIcon(gateShut ? IconId.Lock : IconId.Escape);
            _escape.SetLocked(gateShut ? "The gate is shut on this floor" : null);
            _floor = floor;
            _eyes = nextBoss == null ? (Color?)null : EyesOf(nextBoss);
            Paint(gateShut);
            var rest = new Vector2(0, Foot + _panel.sizeDelta.y * 0.5f);
            Motion.Move(_panel, rest - new Vector2(0, 100), rest, 0.4f, Ease.OutBackSoft);
            MagicText.On(_title).SpellIn(0.035f, true);
        }

        /// <summary>The picture over the words: the stair down in the light of what is below, and the way up, open or shut.</summary>
        public SceneStage Picture => _picture;

        private void Paint(bool shut)
        {
            var below = BiomeCatalog.BiomeFor(_floor + 1);
            string of = below + (shut ? " shut " : " open ") + (_eyes.HasValue ? UiColors.HexOf(_eyes.Value) : string.Empty);
            if (of == _pictureOf) return;
            _pictureOf = of;
            DenScenes.Gate(_picture, below, _eyes, shut);
            DenScenes.Frame(_picture, 3.2f, 1.45f);
        }

        /// <summary>The colour of the eyes on the stair: the boss's own, red for the one nobody names.</summary>
        private static Color EyesOf(string name)
        {
            if (name == GameDirector.SecretBossName) return Palette.Hex(0xFF2A30);
            foreach (BossId boss in Enum.GetValues(typeof(BossId)))
            {
                // "The Bone Colossus" and "Bone Colossus" are the same boss.
                if (!name.EndsWith(BossCatalog.Get(boss).Name.Replace("The ", string.Empty), StringComparison.Ordinal)) continue;
                switch (boss)
                {
                    case BossId.Galio: return Palette.GalioSigil;
                    case BossId.Hexmother: return Palette.Hex(0xD08BFF);
                    case BossId.Colossus: return Palette.Hex(0xFF8A3C);
                    case BossId.ShadeKnight: return Palette.Hex(0x8FA8FF);
                }
            }

            return Palette.Hex(0xFFC860);
        }
    }

    public sealed class PauseView : ScreenView
    {
        private AbandonQuestion _question;

        public event Action Resume;

        /// <summary>The sound button pressed: true asks for the sound to be on.</summary>
        public event Action<bool> SoundWanted;

        private CarvedButton _sound;
        private bool _soundOn = true;

        /// <summary>The sound button: MUTE while the game sounds, SOUND ON while it does not.</summary>
        public CarvedButton SoundButton => _sound;

        public void SetSound(bool on)
        {
            _soundOn = on;
            _sound.SetLabel(on ? "MUTE" : "SOUND ON");
            _sound.SetIcon(on ? IconId.SoundOff : IconId.SoundOn);
        }

        /// <summary>ABANDON RUN pressed and confirmed: the director drops the descent.</summary>
        public event Action Abandon;

        /// <summary>The name of the heir below, for the question (none: "The heir").</summary>
        public Func<string> HeirName { get; set; }

        /// <summary>The question ABANDON RUN asks first, the Hall's own.</summary>
        public AbandonQuestion Question => _question;

        private TMPro.TextMeshProUGUI _help;
        private RectTransform _keys;

        private static readonly (string does, KeySign[] signs)[] FightKeys =
        {
            ("Strike", new[] { KeySign.Tap }), ("Dodge, slash", new[] { KeySign.Arrows }),
            ("Health potion", new[] { KeySign.Health }), ("Rage potion", new[] { KeySign.Rage }),
            ("Class ability", new[] { KeySign.Ability }), ("Satchel", new[] { KeySign.Satchel }),
        };

        /// <summary>While keys or a pad are in use the three lines of help are the keys themselves, in two columns.</summary>
        private void BuildKeys(UiContext ui, RectTransform panel, TMPro.TextMeshProUGUI help)
        {
            _help = help;
            _keys = UiKit.Rect(panel, "KeyHelp", new Vector2(0.5f, 1), new Vector2(0, -300), new Vector2(800, 186));
            for (int i = 0; i < FightKeys.Length; i++)
            {
                var at = new Vector2(i % 2 == 0 ? -400f : 30f, 62f - i / 2 * 62f);
                var words = ui.Type.Text(_keys, "Does" + i, FightKeys[i].does, TextStyle.Caption, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(230, 56), TMPro.TextAlignmentOptions.Left);
                words.fontSize = 30;
                words.color = TypeKit.Parchment;
                words.enableAutoSizing = true;
                words.fontSizeMin = UiSpace.MinText;
                words.fontSizeMax = 30;
                words.rectTransform.pivot = new Vector2(0f, 0.5f);
                words.rectTransform.anchoredPosition = at + new Vector2(140f, 0f);
                KeyRow row = null;
                row = KeyRow.Create(_keys, "Key" + i, 50f, () =>
                {
                    // The caps end where the words begin, so the words of a column stand in one line.
                    if (row != null) row.Rect.anchoredPosition = at + new Vector2(124f - row.Width, 0f);
                });
                row.Show(FightKeys[i].signs);
            }

            Controls.DeviceChanged += PickHelp;
            PickHelp();
        }

        private void OnDestroy() => Controls.DeviceChanged -= PickHelp;

        private void PickHelp()
        {
            _help.gameObject.SetActive(!Controls.ByKeys);
            _keys.gameObject.SetActive(Controls.ByKeys);
        }

        /// <summary>A pause opens on the sheet itself, never on a question left from the last one.</summary>
        public override void Show()
        {
            _question.Dismiss();
            base.Show();
        }

        public static PauseView Create(UiContext ui, Transform parent)
        {
            var root = UiKit.Stretch(parent, "Pause");
            var view = root.gameObject.AddComponent<PauseView>();
            view.Init(ui, root);
            ui.Chrome.Scrim(root, "Shade", 0.72f);
            var panel = ui.Chrome.Panel(root, "Panel", new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(900, 960));
            var title = ui.Type.Text(panel, "Title", "PAUSED", TextStyle.Banner, new Vector2(0.5f, 1), new Vector2(0, -110), new Vector2(820, 120));
            title.fontSize = 84;
            ui.Chrome.Divider(panel, new Vector2(0.5f, 1), new Vector2(0, -190), 560f, 0.6f);
            // A phone has no keys, in the app or in its browser: the same three lines say what the fingers do.
            string help = Phone.IsHandheld || WebBridge.TouchFirst
                ? "Tap, swipe and hold as each cue asks\nPotions and the ability are on the buttons\nThe run waits here until you resume"
                : "Strike: tap, click, SPACE or J\nHealth potion: H  \u00B7  Rage potion: R\nPause: P or ESC";
            var keys = ui.Type.Text(panel, "Keys", help, TextStyle.Caption,
                new Vector2(0.5f, 1), new Vector2(0, -300), new Vector2(800, 170));
            keys.fontSize = 32;
            keys.color = TypeKit.Parchment;
            view.BuildKeys(ui, panel, keys);
            ui.Chrome.Button(panel, "Resume", "RESUME", new Vector2(0.5f, 0), new Vector2(0, 410), new Vector2(700, 140), ButtonKind.Primary, () => view.Resume?.Invoke(), IconId.Descend);
            view._sound = ui.Chrome.Button(panel, "Sound", "MUTE", new Vector2(0.5f, 0), new Vector2(0, 260), new Vector2(700, 124), ButtonKind.Secondary, () => view.SoundWanted?.Invoke(!view._soundOn), IconId.SoundOff);
            ui.Chrome.Button(panel, "Abandon", "ABANDON RUN", new Vector2(0.5f, 0), new Vector2(0, 114), new Vector2(700, 124), ButtonKind.Danger, () => view._question.Ask(view.HeirName?.Invoke()), IconId.Close);
            view._question = AbandonQuestion.Create(ui, root);
            view._question.Confirmed += () => view.Abandon?.Invoke();
            return view;
        }
    }

    /// <summary>Full-screen fade for floor transitions, plus the edge vignette that flashes red on hits.</summary>
    public sealed class Fader : MonoBehaviour
    {
        private Image _black;
        private Image _vignette;
        private float _hurt;

        public static Fader Create(Transform parent)
        {
            var root = UiKit.Stretch(parent, "Fader");
            var fader = root.gameObject.AddComponent<Fader>();
            // Under every screen, not in the fader on top of them: it darkens the room's edges, never the HUD's labels or a menu's corners.
            fader._vignette = UiKit.Image(UiKit.Stretch(parent, "Vignette"), SpriteFactory.Vignette, new Color(0, 0, 0, 0.75f));
            fader._vignette.preserveAspect = false; // the square sprite must stretch to the screen, or it draws as a dark square
            fader._vignette.transform.SetAsFirstSibling();
            fader._black = UiKit.Image(UiKit.Stretch(root, "Black"), null, new Color(0, 0, 0, 0));
            return fader;
        }

        public void Hurt(float amount) => _hurt = Mathf.Clamp01(_hurt + amount);

        public IEnumerator FadeOut(float seconds) => Tween.Run(seconds, t => _black.color = new Color(0, 0, 0, t), Tween.Linear);

        public IEnumerator FadeIn(float seconds) => Tween.Run(seconds, t => _black.color = new Color(0, 0, 0, 1 - t), Tween.Linear);

        public void SetBlack(float alpha) => _black.color = new Color(0, 0, 0, alpha);

        /// <summary>Nothing of the world shows now: what changes, changes unseen.</summary>
        public bool Dark => _black.color.a > 0.99f;

        private void Update()
        {
            _hurt = Mathf.MoveTowards(_hurt, 0, Time.unscaledDeltaTime * 1.8f);
            _vignette.color = Color.Lerp(new Color(0, 0, 0, 0.75f), new Color(0.75f, 0.05f, 0.1f, 0.95f), _hurt);
        }
    }
}
