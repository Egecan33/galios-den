using System;
using System.Collections;
using GaliosDen.Game.Art;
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
            _panel = Ui.Chrome.Panel(Root, "Panel", new Vector2(0.5f, 0), new Vector2(0, 560), new Vector2(960, 800));
            _title = Ui.Type.Text(_panel, "Title", "", TextStyle.Heading, new Vector2(0.5f, 1), new Vector2(0, -92), new Vector2(880, 90));
            _title.enableWordWrapping = false;
            _title.enableAutoSizing = true;
            _title.fontSizeMin = 40;
            _title.fontSizeMax = 66;
            Ui.Type.Gold(_title);
            Ui.Chrome.Divider(_panel, new Vector2(0.5f, 1), new Vector2(0, -160), 640f, 0.6f);
            _carry = Ui.Type.Text(_panel, "Carry", "", TextStyle.Body, new Vector2(0.5f, 1), new Vector2(0, -214), new Vector2(860, 60));
            _carry.color = TypeKit.Ivory;
            _warning = Ui.Type.Text(_panel, "Warning", "", TextStyle.LoreItalic, new Vector2(0.5f, 1), new Vector2(0, -296), new Vector2(860, 110));
            _warning.color = TypeKit.Parchment;
            _descend = Ui.Chrome.Button(_panel, "Descend", "DESCEND", new Vector2(0.5f, 0), new Vector2(0, 300), new Vector2(820, 140), ButtonKind.Primary, () => Descend?.Invoke(), IconId.Descend);
            _escape = Ui.Chrome.Button(_panel, "Escape", "ESCAPE", new Vector2(0.5f, 0), new Vector2(0, 130), new Vector2(820, 120), ButtonKind.Secondary, () => Escape?.Invoke(), IconId.Escape);
            _escape.LockedTap += reason => Ui.Deny(reason);
        }

        /// <param name="nextBoss">The boss waiting on the next floor, or null.</param>
        /// <param name="gateShut">A den event shut this floor's gate: ESCAPE is shown locked and cannot be taken.</param>
        public void Show(int floor, int gold, int hp, int maxHp, string nextBoss, int servants, bool gateShut = false)
        {
            _title.text = $"FLOOR {floor} CLEARED";
            string goldHex = UiColors.HexOf(UiColors.Gold);
            string heal = UiColors.HexOf(UiColors.Heal);
            _carry.text = $"You carry <color=#{goldHex}>{gold} gold</color> and <color=#{heal}>{hp}/{maxHp} HP</color>";
            string danger = UiColors.HexOf(UiColors.Danger);
            _warning.text = nextBoss != null
                ? $"<color=#{danger}>{nextBoss} guards floor {floor + 1}.</color>" + (servants > 0 ? $" {servants} servant{(servants > 1 ? "s" : "")} fed it." : "") + "\nFall, and the gold is lost."
                : $"Floor {floor + 1} waits below.\nFall, and the gold is lost.";
            if (gateShut) _warning.text = _warning.text.Replace("Fall, and the gold is lost.", $"<color=#{danger}>The gate is shut: the only way is down.</color>");
            _descend.SetLabel($"DESCEND TO FLOOR {floor + 1}");
            _escape.SetLabel(gateShut ? "THE GATE IS SHUT" : $"ESCAPE WITH {gold}");
            _escape.SetIcon(gateShut ? IconId.Lock : IconId.Escape);
            _escape.SetLocked(gateShut ? "The gate is shut on this floor" : null);
            Show();
            Motion.Move(_panel, new Vector2(0, 460), new Vector2(0, 560), 0.4f, Ease.OutBackSoft);
            MagicText.On(_title).SpellIn(0.035f, true);
        }
    }

    public sealed class PauseView : ScreenView
    {
        public event Action Resume;
        public event Action Abandon;

        public static PauseView Create(UiContext ui, Transform parent)
        {
            var root = UiKit.Stretch(parent, "Pause");
            var view = root.gameObject.AddComponent<PauseView>();
            view.Init(ui, root);
            ui.Chrome.Scrim(root, "Shade", 0.72f);
            var panel = ui.Chrome.Panel(root, "Panel", new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(900, 820));
            var title = ui.Type.Text(panel, "Title", "PAUSED", TextStyle.Banner, new Vector2(0.5f, 1), new Vector2(0, -110), new Vector2(820, 120));
            title.fontSize = 84;
            ui.Chrome.Divider(panel, new Vector2(0.5f, 1), new Vector2(0, -190), 560f, 0.6f);
            var keys = ui.Type.Text(panel, "Keys", "Strike: tap, click, SPACE or J\nHealth potion: H  \u00B7  Rage potion: R\nPause: P or ESC", TextStyle.Caption,
                new Vector2(0.5f, 1), new Vector2(0, -290), new Vector2(800, 150));
            keys.color = TypeKit.Parchment;
            ui.Chrome.Button(panel, "Resume", "RESUME", new Vector2(0.5f, 0), new Vector2(0, 290), new Vector2(700, 140), ButtonKind.Primary, () => view.Resume?.Invoke(), IconId.Descend);
            ui.Chrome.Button(panel, "Abandon", "ABANDON RUN", new Vector2(0.5f, 0), new Vector2(0, 120), new Vector2(700, 116), ButtonKind.Danger, () => view.Abandon?.Invoke(), IconId.Close);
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
            fader._vignette = UiKit.Image(UiKit.Stretch(root, "Vignette"), SpriteFactory.Vignette, new Color(0, 0, 0, 0.75f));
            fader._vignette.preserveAspect = false; // the square sprite must stretch to the screen, or it draws as a dark square
            fader._black = UiKit.Image(UiKit.Stretch(root, "Black"), null, new Color(0, 0, 0, 0));
            return fader;
        }

        public void Hurt(float amount) => _hurt = Mathf.Clamp01(_hurt + amount);

        public IEnumerator FadeOut(float seconds) => Tween.Run(seconds, t => _black.color = new Color(0, 0, 0, t), Tween.Linear);

        public IEnumerator FadeIn(float seconds) => Tween.Run(seconds, t => _black.color = new Color(0, 0, 0, 1 - t), Tween.Linear);

        public void SetBlack(float alpha) => _black.color = new Color(0, 0, 0, alpha);

        private void Update()
        {
            _hurt = Mathf.MoveTowards(_hurt, 0, Time.unscaledDeltaTime * 1.8f);
            _vignette.color = Color.Lerp(new Color(0, 0, 0, 0.75f), new Color(0.75f, 0.05f, 0.1f, 0.95f), _hurt);
        }
    }
}
