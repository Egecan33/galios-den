using System;
using System.Collections;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Runs;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>Shared behaviour for full-screen menus: fade and pop in, hide instantly.</summary>
    public abstract class ScreenView : MonoBehaviour
    {
        protected UiKit Ui;
        protected RectTransform Root;
        private CanvasGroup _group;

        protected void Init(UiKit ui, RectTransform root)
        {
            Ui = ui;
            Root = root;
            _group = root.gameObject.AddComponent<CanvasGroup>();
            root.gameObject.SetActive(false);
        }

        public bool Visible => Root.gameObject.activeSelf;

        public virtual void Show()
        {
            Root.gameObject.SetActive(true);
            StopAllCoroutines();
            StartCoroutine(Tween.Run(0.3f, t =>
            {
                _group.alpha = t;
                Root.localScale = Vector3.one * Mathf.LerpUnclamped(0.92f, 1f, t);
            }, Tween.EaseOutBack));
        }

        public void Hide() => Root.gameObject.SetActive(false);
    }

    public sealed class HomeView : ScreenView
    {
        private TextMeshProUGUI _title;
        private TextMeshProUGUI _best;
        private TextMeshProUGUI _wallet;
        private TextMeshProUGUI _sound;
        private TextMeshProUGUI _motion;
        private readonly UpgradeCard[] _cards = new UpgradeCard[3];
        private Progression _progression;

        public event Action Descend;
        public event Action<UpgradeType> Buy;
        public event Action ToggleSound;
        public event Action ToggleMotion;

        public static HomeView Create(UiKit ui, Transform parent)
        {
            var root = UiKit.Stretch(parent, "Home");
            var view = root.gameObject.AddComponent<HomeView>();
            view.Init(ui, root);
            view.Build();
            return view;
        }

        private void Build()
        {
            var top = new Vector2(0.5f, 1);
            var shade = UiKit.Image(UiKit.Stretch(Root, "Shade"), null, new Color(0.04f, 0.02f, 0.07f, 0.35f));
            shade.raycastTarget = false;

            Ui.Label(Root, "Kicker", "EGECAN AKTAN PRESENTS", 30, Palette.InkSoft, top, new Vector2(0, -170), new Vector2(900, 50), outline: 0.25f);
            _title = Ui.Label(Root, "Title", "GALIO'S DEN", 150, Palette.Gold, top, new Vector2(0, -290), new Vector2(1060, 190), outline: 0.22f);
            _title.characterSpacing = -2;
            Ui.Label(Root, "Tagline", "One tap. One den. Know when to leave.", 40, Palette.Ink, top, new Vector2(0, -400), new Vector2(1000, 60), bold: false, outline: 0.25f);

            var stats = UiKit.Panel(Root, "Stats", top, new Vector2(0, -510), new Vector2(760, 110)).rectTransform;
            UiKit.Image(UiKit.Rect(stats, "Coin", new Vector2(0, 0.5f), new Vector2(70, 0), new Vector2(66, 66)), SpriteFactory.Coin, Color.white);
            _wallet = Ui.Label(stats, "Wallet", "0", 50, Palette.Gold, new Vector2(0, 0.5f), new Vector2(230, 0), new Vector2(240, 80), TextAlignmentOptions.Left);
            _best = Ui.Label(stats, "Best", "BEST 0", 40, Palette.Ink, new Vector2(1, 0.5f), new Vector2(-190, 0), new Vector2(340, 80), TextAlignmentOptions.Right);

            var bottom = new Vector2(0.5f, 0);
            for (int i = 0; i < 3; i++)
            {
                var type = (UpgradeType)i;
                _cards[i] = new UpgradeCard(Ui, Root, type, new Vector2((i - 1) * 330, 690), () => Buy?.Invoke(type));
            }

            Ui.Button(Root, "Descend", "DESCEND", bottom, new Vector2(0, 410), new Vector2(720, 170), Palette.Button, Palette.ButtonInk,
                () => Descend?.Invoke(), SpriteFactory.Sword, 76);

            var soundButton = Ui.Button(Root, "Sound", "SOUND ON", bottom, new Vector2(-190, 250), new Vector2(340, 96), Palette.Panel, Palette.Ink, () => ToggleSound?.Invoke(), fontSize: 36);
            _sound = soundButton.GetComponentInChildren<TextMeshProUGUI>();
            var motionButton = Ui.Button(Root, "Motion", "MOTION FULL", bottom, new Vector2(190, 250), new Vector2(340, 96), Palette.Panel, Palette.Ink, () => ToggleMotion?.Invoke(), fontSize: 36);
            _motion = motionButton.GetComponentInChildren<TextMeshProUGUI>();

            Ui.Label(Root, "Credit", "Unity edition of a Java console game · tap, click or press SPACE", 28, Palette.InkSoft, bottom, new Vector2(0, 120), new Vector2(1000, 90), bold: false, outline: 0.25f);
        }

        public void Bind(Progression progression)
        {
            _progression = progression;
            Refresh();
        }

        public void Refresh()
        {
            if (_progression == null) return;
            _wallet.text = _progression.Wallet.ToString();
            _best.text = $"BEST <color=#FFD23F>{_progression.BestScore}</color>";
            _sound.text = _progression.Muted ? "SOUND OFF" : "SOUND ON";
            _motion.text = _progression.ReducedMotion ? "MOTION REDUCED" : "MOTION FULL";
            foreach (var card in _cards) card.Refresh(_progression);
        }

        private void Update()
        {
            if (!Visible) return;
            float t = Time.unscaledTime;
            _title.rectTransform.localScale = Vector3.one * (1f + Mathf.Sin(t * 2.1f) * 0.015f);
            _title.rectTransform.localEulerAngles = new Vector3(0, 0, Mathf.Sin(t * 1.3f) * 1.2f);
        }

        private sealed class UpgradeCard
        {
            private readonly UpgradeType _type;
            private readonly TextMeshProUGUI _level;
            private readonly Button _button;
            private readonly TextMeshProUGUI _price;

            public UpgradeCard(UiKit ui, RectTransform parent, UpgradeType type, Vector2 position, Action onBuy)
            {
                _type = type;
                var anchor = new Vector2(0.5f, 0);
                var card = UiKit.Panel(parent, "Upgrade " + type, anchor, position, new Vector2(300, 330)).rectTransform;
                var icon = type == UpgradeType.Sword ? SpriteFactory.Sword : type == UpgradeType.Heart ? SpriteFactory.Heart : SpriteFactory.HealthFlask;
                UiKit.Image(UiKit.Rect(card, "Icon", new Vector2(0.5f, 1), new Vector2(0, -78), new Vector2(100, 100)), icon, Color.white);
                string title = type == UpgradeType.Sword ? "SWORD" : type == UpgradeType.Heart ? "HEART" : "FLASK";
                string blurb = type == UpgradeType.Sword ? "+3 damage" : type == UpgradeType.Heart ? "+15 max HP" : "+1 potion";
                ui.Label(card, "Title", title, 38, Palette.Ink, new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(280, 50));
                ui.Label(card, "Blurb", blurb, 28, Palette.InkSoft, new Vector2(0.5f, 1), new Vector2(0, -188), new Vector2(280, 40), bold: false, outline: 0);
                _level = ui.Label(card, "Level", "", 30, Palette.Gold, new Vector2(0.5f, 1), new Vector2(0, -224), new Vector2(280, 40));
                _button = ui.Button(card, "Buy", "60", new Vector2(0.5f, 0), new Vector2(0, 56), new Vector2(240, 80), Palette.ButtonAlt, Palette.Ink, onBuy, SpriteFactory.Coin, 38);
                _price = _button.GetComponentInChildren<TextMeshProUGUI>();
            }

            public void Refresh(Progression progression)
            {
                int level = progression.Level(_type);
                int max = GaliosDen.Core.Rules.Balance.UpgradeMaxLevel(_type);
                _level.text = new string('●', level) + "<color=#5A4E73>" + new string('●', max - level) + "</color>";
                int? cost = progression.NextCost(_type);
                _price.text = cost.HasValue ? cost.Value.ToString() : "MAX";
                _button.interactable = progression.CanBuy(_type);
            }
        }
    }

    public sealed class GateView : ScreenView
    {
        private TextMeshProUGUI _title;
        private TextMeshProUGUI _detail;
        private TextMeshProUGUI _escapeLabel;
        private TextMeshProUGUI _descendLabel;

        public event Action Descend;
        public event Action Escape;

        public static GateView Create(UiKit ui, Transform parent)
        {
            var root = UiKit.Stretch(parent, "Gate");
            var view = root.gameObject.AddComponent<GateView>();
            view.Init(ui, root);
            view.Build();
            return view;
        }

        private void Build()
        {
            var panel = UiKit.Panel(Root, "Panel", new Vector2(0.5f, 0), new Vector2(0, 560), new Vector2(940, 760)).rectTransform;
            _title = Ui.Label(panel, "Title", "", 76, Palette.Gold, new Vector2(0.5f, 1), new Vector2(0, -90), new Vector2(880, 110));
            _detail = Ui.Label(panel, "Detail", "", 38, Palette.Ink, new Vector2(0.5f, 1), new Vector2(0, -235), new Vector2(860, 170), bold: false, outline: 0.2f);
            var descend = Ui.Button(panel, "Descend", "DESCEND", new Vector2(0.5f, 0), new Vector2(0, 330), new Vector2(780, 150), Palette.ButtonAlt, Palette.Ink, () => Descend?.Invoke(), SpriteFactory.Sword, 60);
            _descendLabel = descend.GetComponentInChildren<TextMeshProUGUI>();
            var escape = Ui.Button(panel, "Escape", "ESCAPE", new Vector2(0.5f, 0), new Vector2(0, 140), new Vector2(780, 150), Palette.Button, Palette.ButtonInk, () => Escape?.Invoke(), SpriteFactory.Coin, 56);
            _escapeLabel = escape.GetComponentInChildren<TextMeshProUGUI>();
        }

        /// <param name="nextBoss">The boss waiting on the next floor, or null.</param>
        public void Show(int floor, int gold, int hp, int maxHp, string nextBoss, int servants)
        {
            _title.text = $"FLOOR {floor} CLEARED";
            string warning = nextBoss != null
                ? $"<color=#FF5D73>{nextBoss} guards floor {floor + 1}.</color>" + (servants > 0 ? $" {servants} servant{(servants > 1 ? "s" : "")} fed it." : "")
                : $"Floor {floor + 1} waits below.";
            _detail.text = $"You carry <color=#FFD23F>{gold} gold</color> and <color=#7CF29A>{hp}/{maxHp} HP</color>.\n{warning}\nFall, and you lose it all.";
            _descendLabel.text = $"DESCEND TO FLOOR {floor + 1}";
            _escapeLabel.text = $"ESCAPE WITH {gold}";
            Show();
        }
    }

    public sealed class ResultView : ScreenView
    {
        private TextMeshProUGUI _title;
        private TextMeshProUGUI _quote;
        private TextMeshProUGUI _gold;
        private TextMeshProUGUI _stats;
        private TextMeshProUGUI _ribbon;
        private Image _icon;

        public event Action Again;
        public event Action Home;

        public static ResultView Create(UiKit ui, Transform parent)
        {
            var root = UiKit.Stretch(parent, "Result");
            var view = root.gameObject.AddComponent<ResultView>();
            view.Init(ui, root);
            view.Build();
            return view;
        }

        private void Build()
        {
            UiKit.Image(UiKit.Stretch(Root, "Shade"), null, new Color(0.03f, 0.01f, 0.05f, 0.6f), raycast: true);
            var panel = UiKit.Panel(Root, "Panel", new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(940, 1080)).rectTransform;
            _icon = UiKit.Image(UiKit.Rect(panel, "Icon", new Vector2(0.5f, 1), new Vector2(0, -120), new Vector2(150, 150)), SpriteFactory.Coin, Color.white);
            _title = Ui.Label(panel, "Title", "", 80, Palette.Gold, new Vector2(0.5f, 1), new Vector2(0, -270), new Vector2(900, 120));
            _quote = Ui.Label(panel, "Quote", "", 36, Palette.InkSoft, new Vector2(0.5f, 1), new Vector2(0, -360), new Vector2(860, 90), bold: false, outline: 0.2f);
            _gold = Ui.Label(panel, "Gold", "", 92, Palette.Gold, new Vector2(0.5f, 1), new Vector2(0, -480), new Vector2(860, 130));
            _ribbon = Ui.Label(panel, "Ribbon", "NEW BEST!", 48, Palette.Perfect, new Vector2(0.5f, 1), new Vector2(0, -570), new Vector2(700, 70));
            _stats = Ui.Label(panel, "Stats", "", 36, Palette.Ink, new Vector2(0.5f, 1), new Vector2(0, -665), new Vector2(860, 110), bold: false, outline: 0.2f);
            Ui.Button(panel, "Again", "DESCEND AGAIN", new Vector2(0.5f, 0), new Vector2(0, 260), new Vector2(760, 150), Palette.Button, Palette.ButtonInk, () => Again?.Invoke(), SpriteFactory.Sword, 58);
            Ui.Button(panel, "Home", "HOME", new Vector2(0.5f, 0), new Vector2(0, 100), new Vector2(760, 110), Palette.Panel, Palette.Ink, () => Home?.Invoke(), fontSize: 46);
        }

        public void Show(RunResult result, bool newBest)
        {
            bool escaped = result.Outcome == RunOutcome.Escaped;
            _icon.sprite = escaped ? SpriteFactory.Coin : SpriteFactory.Skull;
            _title.text = escaped ? "ESCAPED!" : "YOU DON'T EXIST ANYMORE";
            _title.color = escaped ? Palette.Gold : Palette.Miss;
            _title.fontSize = escaped ? 96 : 64;
            _quote.text = escaped
                ? "You leave the den with grateful eyes."
                : "No loot for whom does not exist.";
            _gold.text = escaped ? $"+{result.GoldBanked}" : $"<color=#FF5D73>-{result.GoldLost}</color>";
            _ribbon.gameObject.SetActive(escaped && newBest);
            _stats.text = $"Floor {result.Floor}  ·  {result.Kills} defeated  ·  {result.BossesDefeated} Galio";
            Show();
            if (escaped) StartCoroutine(CountUp(result.GoldBanked));
        }

        private IEnumerator CountUp(int gold)
        {
            yield return Tween.Run(0.8f, t => _gold.text = "+" + Mathf.RoundToInt(gold * t));
        }
    }

    public sealed class PauseView : ScreenView
    {
        public event Action Resume;
        public event Action Abandon;

        public static PauseView Create(UiKit ui, Transform parent)
        {
            var root = UiKit.Stretch(parent, "Pause");
            var view = root.gameObject.AddComponent<PauseView>();
            view.Init(ui, root);
            UiKit.Image(UiKit.Stretch(root, "Shade"), null, new Color(0.03f, 0.01f, 0.05f, 0.7f), raycast: true);
            ui.Label(root, "Title", "PAUSED", 110, Palette.Ink, new Vector2(0.5f, 0.5f), new Vector2(0, 300), new Vector2(900, 150));
            ui.Label(root, "Keys", "Strike: tap, click, SPACE or J\nHealth potion: H   ·   Rage potion: R   ·   Pause: P or ESC", 34, Palette.InkSoft,
                new Vector2(0.5f, 0.5f), new Vector2(0, 170), new Vector2(940, 120), bold: false, outline: 0.2f);
            ui.Button(root, "Resume", "RESUME", new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(700, 150), Palette.Button, Palette.ButtonInk, () => view.Resume?.Invoke(), fontSize: 60);
            ui.Button(root, "Abandon", "ABANDON RUN", new Vector2(0.5f, 0.5f), new Vector2(0, -200), new Vector2(700, 120), Palette.Panel, Palette.Miss, () => view.Abandon?.Invoke(), fontSize: 46);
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
