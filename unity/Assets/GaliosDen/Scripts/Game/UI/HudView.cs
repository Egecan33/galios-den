using System;
using System.Collections;
using GaliosDen.Core.Model;
using GaliosDen.Core.Rules;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>In-run interface: floor progress, gold, the two health bars and the potion buttons.</summary>
    public sealed class HudView : MonoBehaviour
    {
        private TextMeshProUGUI _floor;
        private Image[] _pips;
        private TextMeshProUGUI _gold;
        private RectTransform _goldIcon;
        private RectTransform _enemyPanel;
        private TextMeshProUGUI _enemyName;
        private Bar _enemyBar;
        private TextMeshProUGUI _enemyNote;
        private Bar _heroBar;
        private TextMeshProUGUI _heroHp;
        private Button _health;
        private TextMeshProUGUI _healthCount;
        private Button _rage;
        private TextMeshProUGUI _rageCount;
        private Image[] _rageCharges;
        private TextMeshProUGUI _hint;
        private int _shownGold;
        private Coroutine _goldRoutine;

        public event Action PausePressed;
        public event Action HealthPressed;
        public event Action RagePressed;

        public RectTransform GoldTarget => _goldIcon;
        public RectTransform HealthTarget => (RectTransform)_health.transform;
        public RectTransform RageTarget => (RectTransform)_rage.transform;

        public static HudView Create(UiKit ui, Transform parent)
        {
            var root = UiKit.Stretch(parent, "HUD");
            var hud = root.gameObject.AddComponent<HudView>();
            hud.Build(ui, root);
            return hud;
        }

        private void Build(UiKit ui, RectTransform root)
        {
            var top = new Vector2(0.5f, 1f);
            ui.Button(root, "Pause", "", new Vector2(0, 1), new Vector2(90, -95), new Vector2(120, 120),
                Palette.Panel, Palette.Ink, () => PausePressed?.Invoke(), SpriteFactory.Pause);

            _floor = ui.Label(root, "Floor", "FLOOR 1", 58, Palette.Ink, top, new Vector2(0, -70), new Vector2(700, 80));
            _pips = new Image[Balance.FloorSize];
            for (int i = 0; i < _pips.Length; i++)
            {
                var rt = UiKit.Rect(root, "Pip", top, new Vector2((i - 2) * 58, -138), new Vector2(38, 38));
                _pips[i] = UiKit.Image(rt, SpriteFactory.Disc, Palette.InkSoft.WithAlpha(0.35f));
            }

            var goldBox = UiKit.Panel(root, "GoldBox", new Vector2(1, 1), new Vector2(-170, -95), new Vector2(270, 96)).rectTransform;
            _goldIcon = UiKit.Rect(goldBox, "Coin", new Vector2(0, 0.5f), new Vector2(52, 0), new Vector2(70, 70));
            UiKit.Image(_goldIcon, SpriteFactory.Coin, Color.white);
            _gold = ui.Label(goldBox, "Gold", "0", 52, Palette.Gold, new Vector2(0.5f, 0.5f), new Vector2(30, 0), new Vector2(170, 80), TextAlignmentOptions.Right);

            _enemyPanel = UiKit.Rect(root, "Enemy", top, new Vector2(0, -255), new Vector2(760, 200));
            _enemyName = ui.Label(_enemyPanel, "Name", "", 46, Palette.Ink, new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(760, 64));
            _enemyBar = ui.Bar(_enemyPanel, "Bar", new Vector2(0.5f, 1), new Vector2(0, -92), new Vector2(660, 46), Palette.Miss);
            _enemyNote = ui.Label(_enemyPanel, "Note", "", 32, Palette.InkSoft, new Vector2(0.5f, 1), new Vector2(0, -146), new Vector2(760, 50), outline: 0.25f);

            var bottom = new Vector2(0.5f, 0f);
            var heart = UiKit.Rect(root, "Heart", bottom, new Vector2(-330, 300), new Vector2(84, 84));
            UiKit.Image(heart, SpriteFactory.Heart, Color.white);
            _heroBar = ui.Bar(root, "HeroBar", bottom, new Vector2(20, 300), new Vector2(600, 54), Palette.Good);
            _heroHp = ui.Label(root, "HeroHp", "100 / 100", 36, Palette.Ink, bottom, new Vector2(20, 300), new Vector2(600, 54));

            _rageCharges = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var rt = UiKit.Rect(root, "Rage", bottom, new Vector2(-60 + i * 60, 375), new Vector2(44, 44));
                _rageCharges[i] = UiKit.Image(rt, SpriteFactory.RageFlask, Color.white);
                rt.gameObject.SetActive(false);
            }

            _health = PotionButton(ui, root, new Vector2(0, 0), new Vector2(165, 165), SpriteFactory.HealthFlask, Palette.Health,
                () => HealthPressed?.Invoke(), out _healthCount);
            _rage = PotionButton(ui, root, new Vector2(1, 0), new Vector2(-165, 165), SpriteFactory.RageFlask, Palette.Rage,
                () => RagePressed?.Invoke(), out _rageCount);

            _hint = ui.Label(root, "Hint", "", 34, Palette.InkSoft, bottom, new Vector2(0, 130), new Vector2(560, 120), outline: 0.25f);
        }

        private Button PotionButton(UiKit ui, RectTransform root, Vector2 anchor, Vector2 position, Sprite icon, Color ring,
            Action onClick, out TextMeshProUGUI count)
        {
            var rt = UiKit.Rect(root, "Potion", anchor, position, new Vector2(200, 200));
            var bg = UiKit.Image(rt, SpriteFactory.Disc, Palette.Panel, raycast: true);
            var edge = UiKit.Image(UiKit.Rect(rt, "Edge", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200, 200)), SpriteFactory.ThinRing, ring);
            edge.raycastTarget = false;
            UiKit.Image(UiKit.Rect(rt, "Icon", new Vector2(0.5f, 0.5f), new Vector2(0, 6), new Vector2(120, 120)), icon, Color.white);
            var badge = UiKit.Rect(rt, "Badge", new Vector2(1, 1), new Vector2(-28, -28), new Vector2(76, 76));
            UiKit.Image(badge, SpriteFactory.Disc, ring);
            count = ui.Label(badge, "Count", "0", 44, Palette.Ink, new Vector2(0.5f, 0.5f), new Vector2(0, 2), new Vector2(76, 76));
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            button.onClick.AddListener(() => onClick());
            rt.gameObject.AddComponent<PressFeedback>();
            return button;
        }

        public void SetFloor(int floor, int slot, bool bossFloor, string themeName)
        {
            _floor.text = $"FLOOR {floor}  <size=70%><color=#CFC6E6>{themeName}</color></size>";
            for (int i = 0; i < _pips.Length; i++)
            {
                int number = i + 1;
                bool boss = bossFloor && number == Balance.FloorSize;
                _pips[i].sprite = boss ? SpriteFactory.Skull : SpriteFactory.Disc;
                _pips[i].color = number < slot ? Palette.Gold
                    : number == slot ? Palette.Ink
                    : boss ? Palette.Miss.WithAlpha(0.8f) : Palette.InkSoft.WithAlpha(0.35f);
                _pips[i].rectTransform.sizeDelta = Vector2.one * (number == slot ? 48 : boss ? 46 : 36);
            }
        }

        public void SetGold(int gold, bool animate)
        {
            if (_goldRoutine != null) StopCoroutine(_goldRoutine);
            if (!animate || !isActiveAndEnabled)
            {
                _shownGold = gold;
                _gold.text = gold.ToString();
                return;
            }

            _goldRoutine = StartCoroutine(CountTo(gold));
        }

        private IEnumerator CountTo(int gold)
        {
            int from = _shownGold;
            yield return Tween.Run(0.35f, t =>
            {
                _shownGold = Mathf.RoundToInt(Mathf.Lerp(from, gold, t));
                _gold.text = _shownGold.ToString();
                _goldIcon.localScale = Vector3.one * (1f + 0.25f * Mathf.Sin(t * Mathf.PI));
            });
        }

        public void ShowEnemy(Enemy enemy, string note)
        {
            _enemyPanel.gameObject.SetActive(true);
            _enemyName.text = enemy.IsBoss ? $"<color=#FFD23F>{enemy.Name.ToUpperInvariant()}</color>" : enemy.Name;
            _enemyName.fontSize = enemy.IsBoss ? 54 : 46;
            _enemyBar.FillColor = enemy.IsBoss ? Palette.GalioGlow : Palette.Miss;
            _enemyBar.Set(1, instant: true);
            _enemyNote.text = note ?? string.Empty;
            StartCoroutine(Tween.Run(0.3f, t => _enemyPanel.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1f, t), Tween.EaseOutBack));
        }

        public void SetEnemyHp(int hp, int max) => _enemyBar.Set(max <= 0 ? 0 : hp / (float)max);

        public void HideEnemy() => _enemyPanel.gameObject.SetActive(false);

        public void SetHero(int hp, int max)
        {
            float f = max <= 0 ? 0 : hp / (float)max;
            _heroBar.Set(f);
            _heroBar.FillColor = f > 0.5f ? Palette.Good : f > 0.25f ? Palette.Perfect : Palette.Miss;
            _heroHp.text = $"{hp} / {max}";
        }

        public void SetPotions(int health, int rage, int charges, bool healthUsable)
        {
            _healthCount.text = health.ToString();
            _rageCount.text = rage.ToString();
            _health.interactable = health > 0 && healthUsable;
            _rage.interactable = rage > 0;
            for (int i = 0; i < _rageCharges.Length; i++)
            {
                _rageCharges[i].gameObject.SetActive(i < Mathf.Min(charges, _rageCharges.Length));
            }
        }

        public void Hint(string text) => _hint.text = text ?? string.Empty;

        public void Bump(RectTransform target)
        {
            if (isActiveAndEnabled) StartCoroutine(Tween.Run(0.25f, t => target.localScale = Vector3.one * (1f + 0.2f * Mathf.Sin(t * Mathf.PI))));
        }
    }
}
