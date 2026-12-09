using System;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// Choosing the next heir. The children stand in the Hall in 3D; a row
    /// of faces picks one; the card below says who they are: class, every
    /// gene with its effect, combos, and in plain words what changes for the
    /// run. REROLL when the Nursery allows it, then CHOOSE.
    /// </summary>
    public sealed class HeirPickerView : MonoBehaviour
    {
        private const float CardHeight = 1010f;
        private const int MaxChildren = 5;
        private const int MaxDeltas = 6;

        private UiContext _ui;
        private RectTransform _root;
        private CanvasGroup _group;

        private TextMeshProUGUI _kicker;
        private TextMeshProUGUI _title;
        private TextMeshProUGUI _subtitle;
        private readonly Portrait[] _faces = new Portrait[MaxChildren];
        private readonly TextMeshProUGUI[] _faceNames = new TextMeshProUGUI[MaxChildren];
        private readonly RectTransform[] _faceSlots = new RectTransform[MaxChildren];

        private RectTransform _card;
        private CanvasGroup _cardBody;
        private TextMeshProUGUI _name;
        private TextMeshProUGUI _class;
        private RectTransform _deltaRow;
        private readonly RectTransform[] _deltas = new RectTransform[MaxDeltas];
        private RectTransform _content;
        private RectTransform _listArea;
        private RectTransform _divider;
        private ScrollRect _scroll;
        private CarvedButton _reroll;
        private CarvedButton _choose;

        private Progression _family;
        private IReadOnlyList<Heir> _offer;
        private int _selected = -1;

        /// <summary>A child was selected (the director lights their place in the Hall).</summary>
        public event Action<int> Selected;

        /// <summary>CHOOSE was pressed for the selected child.</summary>
        public event Action<int> Chosen;

        public event Action Reroll;

        public bool Visible => _root.gameObject.activeSelf;
        public int SelectedIndex => _selected;
        public CarvedButton ChooseButton => _choose;

        public static HeirPickerView Create(UiContext ui, Transform parent)
        {
            var root = UiKit.Stretch(parent, "HeirPicker");
            SafeAreaFitter.Fit(root);
            UiKit.SubCanvas(root, true);
            var view = root.gameObject.AddComponent<HeirPickerView>();
            view._ui = ui;
            view._root = root;
            view.Build();
            root.gameObject.SetActive(false);
            return view;
        }

        private void Build()
        {
            var chrome = _ui.Chrome;
            var type = _ui.Type;
            _group = _root.gameObject.AddComponent<CanvasGroup>();
            var top = new Vector2(0.5f, 1f);

            var topShade = chrome.Sprite(_root, "TopShade", UiArt.Fade, top, new Vector2(0, -240), new Vector2(4000, 480), new Color(0.02f, 0.01f, 0.04f, 0.8f));
            topShade.rectTransform.localScale = new Vector3(1, -1, 1);
            var bottomShade = chrome.Sprite(_root, "BottomShade", UiArt.Fade, new Vector2(0.5f, 0f), new Vector2(0, 560), new Vector2(4000, 1120), new Color(0.02f, 0.01f, 0.04f, 0.85f));
            SafeArea.EdgeCap(_root, "TopCap", true, topShade.color);
            SafeArea.EdgeCap(_root, "BottomCap", false, bottomShade.color);

            _kicker = type.Text(_root, "Kicker", "", TextStyle.Label, top, new Vector2(0, -70), new Vector2(980, 36));
            _kicker.color = UiColors.Gold;
            _kicker.characterSpacing = 6f;
            _title = type.Text(_root, "Title", "Choose the next heir", TextStyle.Banner, top, new Vector2(0, -134), new Vector2(1020, 92));
            _title.fontSize = 70;
            _title.enableWordWrapping = false;
            _title.enableAutoSizing = true;
            _title.fontSizeMin = 40;
            _title.fontSizeMax = 70;
            _subtitle = type.Text(_root, "Subtitle", "", TextStyle.LoreItalic, top, new Vector2(0, -208), new Vector2(980, 44));
            _subtitle.color = TypeKit.Parchment;
            _subtitle.fontSize = 34;

            for (int i = 0; i < MaxChildren; i++)
            {
                var slot = UiKit.Rect(_root, "Face" + i, top, new Vector2(0, -342), new Vector2(170, 190));
                var hit = slot.gameObject.AddComponent<Image>();
                hit.color = new Color(0, 0, 0, 0);
                var button = slot.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.targetGraphic = hit;
                int index = i;
                button.onClick.AddListener(() => Select(index, true));
                _faces[i] = chrome.Portrait(slot, "Portrait", new Vector2(0.5f, 1f), new Vector2(0, -66), 124);
                _faceNames[i] = type.Text(slot, "Name", "", TextStyle.BodyStrong, new Vector2(0.5f, 0f), new Vector2(0, 26), new Vector2(180, 36));
                _faceNames[i].fontSize = 26;
                _faceNames[i].enableWordWrapping = false;
                type.Shaded(_faceNames[i]);
                _faceSlots[i] = slot;
            }

            _card = chrome.Panel(_root, "Card", new Vector2(0.5f, 0f), new Vector2(0, 16 + CardHeight * 0.5f), new Vector2(1032, CardHeight));
            var block = _card.gameObject.AddComponent<Image>();
            block.color = new Color(0, 0, 0, 0);
            var body = UiKit.Stretch(_card, "Body");
            _cardBody = body.gameObject.AddComponent<CanvasGroup>();

            var left = new Vector2(0, 1);
            _name = type.Text(body, "Name", "", TextStyle.Heading, top, new Vector2(0, -66), new Vector2(900, 74));
            _name.enableWordWrapping = false;
            _name.enableAutoSizing = true;
            _name.fontSizeMin = 36;
            _name.fontSizeMax = 58;
            _class = type.Text(body, "Class", "", TextStyle.Body, top, new Vector2(0, -124), new Vector2(940, 44));
            _class.fontSize = 30;
            _class.color = TypeKit.Parchment;
            _class.enableWordWrapping = false;
            _class.overflowMode = TextOverflowModes.Ellipsis;

            _deltaRow = UiKit.Rect(body, "Deltas", top, new Vector2(0, -196), new Vector2(960, 110));
            for (int i = 0; i < MaxDeltas; i++)
            {
                _deltas[i] = chrome.Chip(_deltaRow, "Delta", "+0", IconId.Plus, UiColors.Heal, new Vector2(0.5f, 1f), Vector2.zero, 46f);
                _deltas[i].pivot = new Vector2(0, 1);
            }

            _divider = chrome.Divider(body, top, new Vector2(0, -318), 800f, 0.5f).rectTransform;
            var listArea = UiKit.Stretch(body, "List");
            _listArea = listArea;
            listArea.offsetMin = new Vector2(40, 200);
            listArea.offsetMax = new Vector2(-40, -340);
            _scroll = UiKit.Scroll(listArea, "Genes", Vector4.zero, out _content);

            _reroll = chrome.Button(_card, "Reroll", "REROLL", new Vector2(0.5f, 0f), new Vector2(-318, 100), new Vector2(316, 124), ButtonKind.Secondary, () =>
            {
                _ui.Play(UiCue.Click);
                Reroll?.Invoke();
            }, IconId.Reroll);
            _reroll.LockedTap += _ui.Deny;
            _choose = chrome.Button(_card, "Choose", "CHOOSE", new Vector2(0.5f, 0f), new Vector2(166, 100), new Vector2(620, 136), ButtonKind.Primary, Choose, IconId.Crown);
            _ = left;
        }

        // ---------- Public ----------

        public void Show(Progression family, IReadOnlyList<Heir> offer, bool founding)
        {
            _family = family;
            _offer = offer;
            _root.gameObject.SetActive(true);
            _root.SetAsLastSibling();
            var bloodline = family.Bloodline;
            var parent = bloodline.Current;
            int generation = offer.Count > 0 ? offer[0].Generation : parent.Generation + 1;
            _kicker.text = "GENERATION " + Lexicon.Roman(generation) + "  ·  THE HOUSE OF " + Names.Upper(bloodline.FamilyName, family.Language);
            _subtitle.text = founding ? "The family begins with one of them" : $"The children of {parent.Title}";
            _ui.Type.Gold(_title);

            int count = Mathf.Min(MaxChildren, offer.Count);
            float step = count >= 5 ? 196f : 220f;
            for (int i = 0; i < MaxChildren; i++)
            {
                bool on = i < count;
                _faceSlots[i].gameObject.SetActive(on);
                if (!on) continue;
                _faceSlots[i].anchoredPosition = new Vector2((i - (count - 1) * 0.5f) * step, -342);
                Lexicon.Paint(_faces[i], offer[i]);
                _faceNames[i].text = offer[i].Name;
                Motion.Scale(_faceSlots[i], 0f, 1f, 0.42f, Ease.OutBack, 0.15f + i * 0.07f);
            }

            bool reroll = family.CanReroll;
            _reroll.gameObject.SetActive(true);
            _reroll.SetLocked(reroll ? null : family.Manor.Level(BuildingId.Nursery) >= 2 ? "The reroll is spent for this generation" : "Nursery II gives one reroll per generation");
            _choose.Rect.anchoredPosition = new Vector2(166, 100);

            _selected = -1;
            Select(Mathf.Min(Mathf.Max(0, count / 2), count - 1), false);

            Motion.Fade(_group, 0f, 1f, 0.3f);
            Motion.Move(_card, new Vector2(0, 16 + CardHeight * 0.5f - 140f), new Vector2(0, 16 + CardHeight * 0.5f), 0.5f, Ease.OutBackSoft, 0.1f);
            MagicText.On(_title).SpellIn(0.035f, true);
        }

        public void Hide()
        {
            if (!_root.gameObject.activeSelf) return;
            _root.gameObject.SetActive(false);
        }

        /// <summary>Selects a child (tests, autopilot, keyboard).</summary>
        public void Select(int index, bool sound)
        {
            if (_offer == null || index < 0 || index >= _offer.Count) return;
            bool changed = index != _selected;
            _selected = index;
            if (sound && changed) _ui.Play(UiCue.Click);

            for (int i = 0; i < _offer.Count && i < MaxChildren; i++)
            {
                bool on = i == index;
                _faces[i].SetGlow(UiColors.Gold, on ? 0.6f : 0f);
                _faces[i].SetDim(on ? 1f : 0.62f);
                Motion.ScaleTo(_faceSlots[i], on ? 1.14f : 0.94f, 0.25f, Ease.OutBack);
                _faceNames[i].color = on ? UiColors.Gold : TypeKit.Parchment;
            }

            Fill(_offer[index]);
            if (changed)
            {
                Motion.Fade(_cardBody, 0.2f, 1f, 0.22f);
                Motion.Punch(_card, 0.015f, 0.2f);
                Selected?.Invoke(index);
            }
        }

        public void Choose()
        {
            if (_offer == null || _selected < 0) return;
            _ui.Play(UiCue.Reveal);
            Chosen?.Invoke(_selected);
        }

        // ---------- Card ----------

        private void Fill(Heir child)
        {
            _name.text = child.Title;
            _ui.Type.Gold(_name, glow: false);
            var cls = child.ClassInfo;
            _class.text = $"{cls.Name}  ·  {cls.AbilityName}: {cls.AbilityText}";
            _choose.SetLabel("CHOOSE " + Names.Upper(child.Name, _family.Language));

            int lines = LayoutDeltas(child);
            float top = lines > 1 ? 340f : 282f;
            _divider.anchoredPosition = new Vector2(0, -(top - 22f));
            _listArea.offsetMax = new Vector2(-40, -top);

            HeirCard.Clear(_content);
            float y = HeirCard.GeneList(_ui, _content, child, _family.Bloodline, 4f, 920f, _family.Codex);
            y = HeirCard.Section(_ui, _content, "CLASS", y + 4f);
            y += HeirCard.Line(_ui, _content, cls.PassiveText, TextStyle.Body, TypeKit.Ivory, y, 908f, 12f) + 16f;
            _content.sizeDelta = new Vector2(0, y + 10f);
            _content.anchoredPosition = Vector2.zero;
            _scroll.velocity = Vector2.zero;
        }

        private readonly List<string> _deltaText = new List<string>(8);
        private readonly List<bool> _deltaGood = new List<bool>(8);

        private int LayoutDeltas(Heir child)
        {
            Deltas(child);
            float x = 0f, y = 0f;
            const float width = 960f;
            int lineStart = 0;
            for (int i = 0; i < MaxDeltas; i++)
            {
                var chip = _deltas[i];
                if (i >= _deltaText.Count)
                {
                    chip.gameObject.SetActive(false);
                    continue;
                }

                bool good = _deltaGood[i];
                _ui.Chrome.SetChip(chip, _deltaText[i], good ? IconId.Plus : IconId.Burden, good ? UiColors.Heal : UiColors.Burden);
                if (x + chip.sizeDelta.x > width && x > 0f)
                {
                    Center(lineStart, i, x - 10f, width);
                    x = 0f;
                    y -= 56f;
                    lineStart = i;
                    if (y < -60f)
                    {
                        for (int j = i; j < MaxDeltas; j++) _deltas[j].gameObject.SetActive(false);
                        return 2;
                    }
                }

                chip.gameObject.SetActive(true);
                chip.anchorMin = chip.anchorMax = new Vector2(0, 1);
                chip.anchoredPosition = new Vector2(x, y);
                x += chip.sizeDelta.x + 10f;
                Motion.Scale(chip, 0.7f, 1f, 0.28f, Ease.OutBack, 0.04f * i);
            }

            Center(lineStart, Mathf.Min(_deltaText.Count, MaxDeltas), x - 10f, width);
            return y < 0f ? 2 : 1;
        }

        private void Center(int from, int to, float used, float width)
        {
            float shift = Mathf.Max(0f, (width - used) * 0.5f);
            for (int i = from; i < to; i++)
            {
                if (!_deltas[i].gameObject.activeSelf) continue;
                _deltas[i].anchoredPosition += new Vector2(shift, 0);
            }
        }

        /// <summary>
        /// "What changes": the child's run profile against a gene-less heir of
        /// the same class, in short signed words. Manor bonuses cancel out.
        /// </summary>
        private void Deltas(Heir child)
        {
            _deltaText.Clear();
            _deltaGood.Clear();
            HeroProfile mine;
            HeroProfile plain;
            try
            {
                mine = _family.BuildProfile(child, GameModeId.Bloodline);
                var baseline = new Heir(child.Id, child.ParentId, child.Generation, child.Name, child.Class, Array.Empty<GeneId>(), Array.Empty<GeneId>(), child.Look);
                plain = _family.BuildProfile(baseline, GameModeId.Bloodline);
            }
            catch (Exception)
            {
                return;
            }

            AddInt(mine.MaxHp - plain.MaxHp, "max HP", true);
            AddInt(mine.StartingHealthPotions - plain.StartingHealthPotions, "potions", true);
            AddInt(mine.AttackBonus - plain.AttackBonus, "attack", true);
            AddInt(mine.StartingFocus - plain.StartingFocus, "Focus at start", true);
            AddScale(mine.OutgoingScale / plain.OutgoingScale, "damage dealt", true);
            AddScale(mine.IncomingScale / plain.IncomingScale, "damage taken", false);
            AddScale(mine.RunGoldScale / plain.RunGoldScale, "gold", true);
            AddScale(mine.KillGoldScale / plain.KillGoldScale, "gold per kill", true);
            AddScale(mine.PatternSpeedScale / plain.PatternSpeedScale, "enemy speed", false);
            AddScale(mine.PotionHealScale / plain.PotionHealScale, "potion healing", true);
            AddInt(plain.FocusNeeded - mine.FocusNeeded, "ability cost", true, "Focus");
            AddInt(mine.StartingRagePotions - plain.StartingRagePotions, "rage potions", true);
            AddScale(mine.MinigameSpeedScale / plain.MinigameSpeedScale, "minigame speed", false);
            AddScale(mine.WeakSpotRadiusScale / plain.WeakSpotRadiusScale, "weak spot size", true);
            if (mine.TellLeadSeconds - plain.TellLeadSeconds > 0.01)
            {
                _deltaText.Add($"+{mine.TellLeadSeconds - plain.TellLeadSeconds:0.0}s warning");
                _deltaGood.Add(true);
            }

            if (mine.PotionCap > 0 && plain.PotionCap == 0)
            {
                _deltaText.Add($"carries {mine.PotionCap} potions at most");
                _deltaGood.Add(false);
            }

            int bonus = 0;
            foreach (var gene in child.Genes) bonus += GeneCatalog.Get(gene).GoldBonusPercent;
            if (bonus != 0 && Math.Abs(mine.RunGoldScale - plain.RunGoldScale) < 0.001)
            {
                _deltaText.Add(Lexicon.Signed(bonus) + " gold");
                _deltaGood.Add(bonus > 0);
            }

            if (_deltaText.Count == 0)
            {
                _deltaText.Add(child.Genes.Count == 0 ? "A clean slate" : "Changes how the run looks and feels");
                _deltaGood.Add(true);
            }
        }

        private void AddInt(int delta, string what, bool moreIsGood, string unit = null)
        {
            if (delta == 0) return;
            _deltaText.Add(unit != null ? $"{what}: {(delta > 0 ? "-" : "+")}{Mathf.Abs(delta)} {unit}" : (delta > 0 ? "+" : "") + delta + " " + what);
            _deltaGood.Add(delta > 0 == moreIsGood);
        }

        private void AddScale(double ratio, string what, bool moreIsGood)
        {
            if (double.IsNaN(ratio) || double.IsInfinity(ratio)) return;
            int percent = (int)Math.Round((ratio - 1.0) * 100.0);
            if (percent == 0) return;
            _deltaText.Add(Lexicon.Signed(percent) + " " + what);
            _deltaGood.Add(percent > 0 == moreIsGood);
        }
    }
}
