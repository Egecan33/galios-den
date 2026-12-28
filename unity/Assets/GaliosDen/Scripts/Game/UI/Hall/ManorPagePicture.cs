using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The top of the Manor page: the house on its hill (<see cref="ManorScene"/>).
    /// A tap on a building leans in on it and opens a plate at the picture's
    /// foot with its steps, what it gives now, what the next step gives, and the
    /// price; a tap on the hill leans back out. A coin hangs over what the purse
    /// can pay for. The rows under it buy the same steps without looking.
    /// </summary>
    public sealed partial class ManorPage
    {
        private const float PlateHeight = 176f, BarracksPlateHeight = 236f;

        /// <summary>The least a building's tap area measures, whatever the camera does.</summary>
        internal const float LeastTap = 124f;

        private SceneStage _stage;
        private ManorScene _scene;
        private RectTransform _list;
        private Button _hill;
        private readonly Dictionary<BuildingId, Button> _taps = new Dictionary<BuildingId, Button>();
        private readonly Dictionary<BuildingId, Image> _coins = new Dictionary<BuildingId, Image>();
        private RectTransform _plate;
        private CanvasGroup _plateGroup;
        private TextMeshProUGUI _plateName, _plateNow, _plateNext;
        private RectTransform _plateRow;
        private readonly List<Image> _platePips = new List<Image>();
        private CarvedButton _plateBuy;
        private RectTransform _plateClasses;
        private readonly List<ClassSlot> _plateSlots = new List<ClassSlot>();
        private BuildingId? _chosen;
        private float _listHeight;

        /// <summary>The picture (tests and the lesson's light read it).</summary>
        internal SceneStage Picture => _stage;

        internal ManorScene Scene => _scene;

        /// <summary>The building whose plate is open.</summary>
        internal BuildingId? Chosen => _chosen;

        internal CarvedButton PlateButton => _plateBuy;

        internal Button TapOf(BuildingId id) => _taps[id];

        private void BuildPicture()
        {
            var middle = new Vector2(0.5f, 0.5f);
            _stage = SceneStage.Create(_content, "House", new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 600f));
            var rt = _stage.Rect;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = Vector2.zero;

            _hill = TapArea(rt, "Hill", () => Choose(null));
            var all = (RectTransform)_hill.transform;
            all.anchorMin = Vector2.zero;
            all.anchorMax = Vector2.one;
            all.offsetMin = all.offsetMax = Vector2.zero;

            // Far buildings first, so where two areas touch the nearer one wins.
            BuildingId[] order =
            {
                BuildingId.Nursery, BuildingId.Apothecary, BuildingId.MapRoom, BuildingId.Barracks, BuildingId.Infirmary, BuildingId.FamilyVault, BuildingId.Forge, BuildingId.TrainingYard,
            };
            foreach (var id in order)
            {
                var which = id;
                _taps[id] = TapArea(rt, "Tap " + ManorCatalog.Get(id).Name, () => Choose(_chosen == which ? (BuildingId?)null : which));
            }

            Chrome.SetIn(rt, UiColors.ObsidianRowLow);
            foreach (var id in order)
            {
                var coin = Ui.Chrome.Icon(rt, "Coin", IconId.Coin, middle, Vector2.zero, 46f, UiColors.Gold);
                coin.enabled = false;
                _coins[id] = coin;
            }

            BuildPlate(rt);
        }

        private Button TapArea(RectTransform parent, string name, System.Action tap)
        {
            var rt = UiKit.Rect(parent, name, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(LeastTap, LeastTap));
            var hit = rt.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            hit.canvasRenderer.cullTransparentMesh = true;
            var button = rt.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = hit;
            button.onClick.AddListener(() => tap());
            return button;
        }

        private void BuildPlate(RectTransform picture)
        {
            _plate = Ui.Chrome.Panel(picture, "Plate", new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(0f, PlateHeight), PanelStyle.Row);
            _plate.anchorMin = new Vector2(0f, 0f);
            _plate.anchorMax = new Vector2(1f, 0f);
            _plate.pivot = new Vector2(0.5f, 0f);
            _plate.sizeDelta = new Vector2(-24f, PlateHeight);
            _plate.anchoredPosition = new Vector2(0f, 14f);
            _plateGroup = _plate.gameObject.AddComponent<CanvasGroup>();

            _plateRow = UiKit.Rect(_plate, "Step", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _plateRow.anchorMin = Vector2.zero;
            _plateRow.anchorMax = Vector2.one;
            var left = new Vector2(0f, 1f);
            _plateName = PlateText("Name", TextStyle.Subheading, -14f, 52f, 40f);
            Ui.Type.Gold(_plateName, glow: false);
            _plateNow = PlateText("Now", TextStyle.Label, -74f, 40f, UiSpace.MinText);
            _plateNow.color = UiColors.Heal;
            var arrow = Ui.Chrome.Sprite(_plateRow, "NextMark", UiArt.Diamond, left, new Vector2(46f, -138f), Vector2.one * 22f, UiColors.Gold);
            arrow.raycastTarget = false;
            _plateNext = PlateText("Next", TextStyle.Label, -118f, 40f, UiSpace.MinText);
            _plateNext.rectTransform.anchoredPosition += new Vector2(34f, 0f);
            _plateNext.color = TypeKit.Ivory;
            for (int i = 0; i < 8; i++) _platePips.Add(Ui.Chrome.Sprite(_plateRow, "Pip", UiArt.Diamond, new Vector2(1f, 1f), Vector2.zero, Vector2.one * 24f, UiColors.Gold));
            _plateBuy = Ui.Chrome.Button(_plateRow, "Buy", "BUILD", new Vector2(1f, 1f), new Vector2(SideX, -110f), new Vector2(SideWidth, PriceHeight), ButtonKind.Secondary, BuyChosen, IconId.Coin);
            _plateBuy.LockedTap += _ => BuyChosen();

            _plateClasses = UiKit.Rect(_plate, "Classes", new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, BarracksPlateHeight));
            var classes = HeroClassCatalog.All;
            for (int i = 0; i < classes.Count; i++) _plateSlots.Add(ClassSlot.Create(this, _plateClasses, classes[i], new Vector2((i - (classes.Count - 1) * 0.5f) * 188f, 114f)));
            _plate.gameObject.SetActive(false);
        }

        private TextMeshProUGUI PlateText(string name, TextStyle style, float top, float height, float size)
        {
            var text = Ui.Type.Text(_plateRow, name, "", style, new Vector2(0f, 1f), new Vector2(36f, top), new Vector2(620f, height), TextAlignmentOptions.Left);
            text.rectTransform.pivot = new Vector2(0f, 1f);
            text.fontSize = size;
            text.characterSpacing = 1f;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            return text;
        }

        /// <summary>The picture takes two fifths of the page and leaves the first rows in sight.</summary>
        private void LayPicture()
        {
            float page = _scroll.viewport.rect.height;
            if (page < 100f) return;
            float height = Mathf.Clamp(page * 0.46f, 500f, 760f);
            _stage.Rect.sizeDelta = new Vector2(0f, height);
            _list.anchoredPosition = new Vector2(0f, -height);
            _content.sizeDelta = new Vector2(0f, height + _listHeight);
            if (_scene != null) _scene.Frame(_stage.Rect.rect.width / height);
        }

        private void ShowPicture()
        {
            LayPicture();
            if (_scene == null && Family != null)
            {
                _scene = ManorScene.Build(_stage, ManorState.Of(Family));
                if (_scene == null) return;
                _stage.Shot += Follow;
                LayPicture();
            }

            _stage.Dirty();
        }

        private void RefreshPicture(bool celebrate)
        {
            if (Family == null) return;
            if (_scene != null) _scene.Update(ManorState.Of(Family), celebrate);
            PaintPlate();
        }

        /// <summary>Taps and coins stay on their buildings while the camera moves.</summary>
        private void Follow()
        {
            if (_scene == null) return;
            var half = _stage.Rect.rect.size * 0.5f;
            foreach (var pair in _taps)
            {
                var zone = _scene.Zone(pair.Key);
                var rt = (RectTransform)pair.Value.transform;
                var size = new Vector2(Mathf.Max(LeastTap, zone.width), Mathf.Max(LeastTap, zone.height));
                var at = zone.center;
                // Inside the picture, or not there at all: a leaned-in camera leaves some buildings outside it.
                float minX = Mathf.Max(at.x - size.x * 0.5f, -half.x), maxX = Mathf.Min(at.x + size.x * 0.5f, half.x);
                float minY = Mathf.Max(at.y - size.y * 0.5f, -half.y), maxY = Mathf.Min(at.y + size.y * 0.5f, half.y);
                bool on = maxX - minX >= LeastTap * 0.98f && maxY - minY >= LeastTap * 0.98f;
                if (pair.Value.gameObject.activeSelf != on) pair.Value.gameObject.SetActive(on);
                if (!on) continue;
                rt.anchoredPosition = new Vector2((minX + maxX) * 0.5f, (minY + maxY) * 0.5f);
                rt.sizeDelta = new Vector2(maxX - minX, maxY - minY);
            }

            foreach (var pair in _coins)
            {
                if (!pair.Value.enabled) continue;
                float bob = Motion.Reduced ? 0f : Mathf.Sin(_stage.Clock * 2.4f + (int)pair.Key) * 5f;
                var at = _scene.Crown(pair.Key) + new Vector2(0f, 14f + bob);
                pair.Value.rectTransform.anchoredPosition = new Vector2(Mathf.Clamp(at.x, 40f - half.x, half.x - 40f), Mathf.Min(at.y, half.y - 34f));
            }
        }

        internal void Choose(BuildingId? id)
        {
            if (_scene == null || (!id.HasValue && !_chosen.HasValue)) return;
            bool open = _plate.gameObject.activeSelf;
            _chosen = id;
            _scene.Focus(id);
            Ui.Play(UiCue.Click);
            PaintPlate();
            if (!id.HasValue)
            {
                _plate.gameObject.SetActive(false);
                return;
            }

            _plate.gameObject.SetActive(true);
            if (open || Motion.Reduced)
            {
                Motion.Fade(_plateGroup, open ? 0.5f : 0f, 1f, 0.12f);
                return;
            }

            Motion.Fade(_plateGroup, 0f, 1f, 0.12f);
            Motion.Move(_plate, new Vector2(0f, -40f), new Vector2(0f, 14f), 0.2f, Ease.OutBackSoft);
        }

        /// <summary>Back to the whole hill without a sound (the page was opened again).</summary>
        private void LeanBack()
        {
            _chosen = null;
            _plate.gameObject.SetActive(false);
            if (_scene != null) _scene.Focus(null);
        }

        private void PaintPlate()
        {
            foreach (var pair in _coins)
            {
                bool pays = pair.Key == BuildingId.Barracks ? AnyClassPays() : Family.CheckBuild(pair.Key) == BuildCheck.Ok;
                pair.Value.enabled = _scene != null && pays && _chosen != pair.Key;
            }

            if (!_chosen.HasValue) return;
            var id = _chosen.Value;
            bool barracks = id == BuildingId.Barracks;
            _plate.sizeDelta = new Vector2(-24f, barracks ? BarracksPlateHeight : PlateHeight);
            _plateRow.gameObject.SetActive(!barracks);
            _plateClasses.gameObject.SetActive(barracks);
            if (barracks)
            {
                foreach (var slot in _plateSlots) slot.Refresh(Family);
                return;
            }

            var info = ManorCatalog.Get(id);
            int level = Family.Manor.Level(id);
            _plateName.text = info.Name;
            _plateNow.text = "NOW " + EffectAt(id, level).ToUpperInvariant();
            bool whole = level >= info.MaxLevel;
            _plateNext.text = whole ? string.Empty : EffectAt(id, level + 1);
            _plateRow.Find("NextMark").gameObject.SetActive(!whole);
            for (int i = 0; i < _platePips.Count; i++)
            {
                bool used = i < info.MaxLevel;
                _platePips[i].gameObject.SetActive(used);
                if (!used) continue;
                _platePips[i].rectTransform.anchoredPosition = new Vector2(SideX + (i - (info.MaxLevel - 1) * 0.5f) * PipStep(info.MaxLevel), -28f);
                _platePips[i].rectTransform.sizeDelta = Vector2.one * PipSize(info.MaxLevel);
                _platePips[i].color = i < level ? UiColors.Gold : UiColors.Gold.WithAlpha(0.2f);
            }

            PaintPrice(_plateBuy, id);
        }

        private bool AnyClassPays()
        {
            foreach (var info in HeroClassCatalog.All) if (!Family.Manor.IsUnlocked(info.Id) && Family.CheckUnlock(info.Id) == BuildCheck.Ok) return true;
            return false;
        }

        private void BuyChosen()
        {
            if (!_chosen.HasValue) return;
            var id = _chosen.Value;
            foreach (var row in _rows)
            {
                if (row.Id != id) continue;
                if (Buy(id, row)) Motion.Punch(_plate, 0.03f, 0.22f);
                else Motion.Shake(_plate, 10f, 0.3f);
                return;
            }
        }

        /// <summary>The price on a building's button, or why it cannot be bought.</summary>
        internal BuildCheck PaintPrice(CarvedButton button, BuildingId id)
        {
            var check = Family.CheckBuild(id);
            var cost = Family.Manor.NextCost(id);
            if (check == BuildCheck.Maxed)
            {
                button.SetLabel("BUILT");
                button.SetIcon(IconId.Check);
                button.SetLocked("Fully built");
            }
            else
            {
                button.SetLabel(cost.HasValue ? cost.Value.ToString() : "-");
                button.SetIcon(check == BuildCheck.NeedsBoss ? IconId.Lock : IconId.Coin);
                button.SetLocked(check == BuildCheck.Ok ? null : Lexicon.BuildReason(check, cost, Family.Manor, id));
            }

            return check;
        }

        /// <summary>What a building gives the family at <paramref name="level"/>, in a few words.</summary>
        internal static string EffectAt(BuildingId id, int level)
        {
            switch (id)
            {
                case BuildingId.Forge: return $"+{level * ManorCatalog.ForgeAttackPerLevel} attack";
                case BuildingId.Infirmary: return $"+{level * ManorCatalog.InfirmaryHpPerLevel} max HP";
                case BuildingId.Apothecary: return $"+{level * ManorCatalog.ApothecaryPotionsPerLevel} potions";
                case BuildingId.TrainingYard: return $"+{Mathf.RoundToInt((float)(level * ManorCatalog.TrainingWindowPerLevel) * 100)}% timing";
                case BuildingId.Nursery:
                    return ManorCatalog.NurseryRerolls[level] > 0 ? $"{ManorCatalog.NurseryChildren[level]} children, 1 reroll" : $"{ManorCatalog.NurseryChildren[level]} children";
                case BuildingId.FamilyVault: return $"keeps {ManorCatalog.VaultKeepPercent[level]}% on a fall";
                case BuildingId.MapRoom: return $"start at floor {ManorCatalog.MapRoomStartFloors[level]}";
                default: return string.Empty;
            }
        }
    }
}
