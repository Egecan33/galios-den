using System;
using System.Collections.Generic;
using GaliosDen.Core.Runs;
using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// A den event: the card that comes up between two fights. A small 3D
    /// picture of the thing itself (<see cref="DenScenes"/>), its
    /// title, a few lines of story and two or three choices, each with what
    /// it costs and what it pays written under it. A choice that cannot be
    /// taken is greyed and says why. After the choice the same card shows
    /// what happened and what changed, and waits for CONTINUE.
    /// </summary>
    public sealed class EventCardView : ScreenView
    {
        private const float CardWidth = 1000f;
        private const float TextWidth = 880f;
        private const float RowWidth = 920f;
        private const float RowPad = 36f;
        private const float TagWidth = 340f;
        private const int MaxChoices = 3;
        private const int MaxChanges = 6;
        private static readonly Vector2 Top = new Vector2(0.5f, 1f);

        /// <summary>The picture: the card's width, and as tall as the words leave it.</summary>
        private const float ArtWidth = CardWidth - 44f, LeastArt = 190f, MostArt = 440f, ArtTop = 22f;

        private sealed class ChoiceRow
        {
            public RectTransform Rect;
            public CanvasGroup Group;
            public TextMeshProUGUI Label;
            public TextMeshProUGUI Tag;
            public TextMeshProUGUI Stakes;
            public Image Lock;
            public Image Edge;
            public string LabelText;
            public string StakesText;
            public string Locked;
        }

        private RectTransform _panel;
        private SceneStage _art;
        private DenEventId? _artOf;
        private TextMeshProUGUI _kicker;
        private TextMeshProUGUI _title;
        private Image _divider;
        private TextMeshProUGUI _story;
        private RectTransform _orders;
        private readonly TextMeshProUGUI[] _orderNames = new TextMeshProUGUI[DenEventTuning.VowDeeds];
        private readonly ChoiceRow[] _rows = new ChoiceRow[MaxChoices];
        private TextMeshProUGUI _outcome;
        private TextMeshProUGUI _result;
        private readonly RectTransform[] _changes = new RectTransform[MaxChanges];
        private CarvedButton _continue;
        private readonly List<string> _changeTexts = new List<string>();

        /// <summary>A free choice was tapped: its index on the card.</summary>
        public event Action<int> Chosen;

        /// <summary>CONTINUE was tapped under the result.</summary>
        public event Action Continued;

        /// <summary>The event on the card, or null while the card is down.</summary>
        public DenEventId? EventId { get; private set; }

        /// <summary>How many choices the card offers.</summary>
        public int ChoiceCount { get; private set; }

        /// <summary>True once a choice was made and the card shows what happened.</summary>
        public bool ShowingResult { get; private set; }

        /// <summary>The title on the card.</summary>
        public string Title { get; private set; }

        /// <summary>The line under a made choice, or null before one is made.</summary>
        public string ResultText { get; private set; }

        /// <summary>What the made choice changed, as written on the card.</summary>
        public IReadOnlyList<string> ResultChanges => _changeTexts;

        public string ChoiceLabel(int choice) => InRange(choice) ? _rows[choice].LabelText : null;

        public string ChoiceStakes(int choice) => InRange(choice) ? _rows[choice].StakesText : null;

        /// <summary>Why a choice cannot be taken, or null when it can.</summary>
        public string LockReason(int choice) => InRange(choice) ? _rows[choice].Locked : null;

        /// <summary>The card's size on the 1080-wide canvas (tests check that it fits the screen).</summary>
        public Vector2 CardSize => _panel.sizeDelta;

        private bool InRange(int choice) => choice >= 0 && choice < ChoiceCount;

        public static EventCardView Create(UiContext ui, Transform parent)
        {
            var root = UiKit.Stretch(parent, "EventCard");
            var view = root.gameObject.AddComponent<EventCardView>();
            view.Init(ui, root);
            view.Build();
            return view;
        }

        private void Build()
        {
            var chrome = Ui.Chrome;
            var type = Ui.Type;
            chrome.Scrim(Root, "Scrim", 0.55f);
            _panel = chrome.Panel(Root, "Panel", new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(CardWidth, 1200));

            _art = SceneStage.Create(_panel, "Picture", Top, new Vector2(0f, -(ArtTop + LeastArt * 0.5f)), new Vector2(ArtWidth, LeastArt));
            Chrome.SetIn(_art.Rect, UiColors.ObsidianTop);

            _kicker = type.Text(_panel, "Kicker", "", TextStyle.Label, Top, Vector2.zero, new Vector2(TextWidth, 40));
            _kicker.color = UiColors.Gold.WithAlpha(0.85f);
            _title = type.Text(_panel, "Title", "", TextStyle.Heading, Top, Vector2.zero, new Vector2(TextWidth, 80));
            _title.textWrappingMode = TextWrappingModes.NoWrap;
            _title.enableAutoSizing = true;
            _title.fontSizeMin = 40;
            _title.fontSizeMax = 64;
            type.Gold(_title);
            _divider = chrome.Divider(_panel, Top, Vector2.zero, 620f, 0.6f);
            _story = type.Text(_panel, "Story", "", TextStyle.Lore, Top, Vector2.zero, new Vector2(TextWidth, 100));
            TextPipe.On(_story).Tied = true;
            _story.color = TypeKit.Ivory;
            _story.lineSpacing = 6f;

            // The Carved Hall's three orders, numbered and in order.
            _orders = UiKit.Rect(_panel, "Orders", Top, Vector2.zero, new Vector2(RowWidth, 104));
            float plateWidth = (RowWidth - 24f) / _orderNames.Length;
            for (int i = 0; i < _orderNames.Length; i++)
            {
                float x = (i - (_orderNames.Length - 1) * 0.5f) * (plateWidth + 12f);
                var plate = chrome.Panel(_orders, "Order" + (i + 1), new Vector2(0.5f, 0.5f), new Vector2(x, 0), new Vector2(plateWidth, 96), PanelStyle.Row);
                var number = type.Text(plate, "Number", (i + 1).ToString(), TextStyle.Number, new Vector2(0, 0.5f), new Vector2(34, 0), new Vector2(48, 60));
                type.Gold(number, false);
                _orderNames[i] = type.Text(plate, "Deed", "", TextStyle.Label, new Vector2(0.5f, 0.5f), new Vector2(25, 0), new Vector2(plateWidth - 66, 84));
                _orderNames[i].color = TypeKit.Ivory;
                _orderNames[i].enableAutoSizing = true;
                _orderNames[i].characterSpacing = 0f;
                _orderNames[i].lineSpacing = -14f;
                _orderNames[i].fontSizeMin = 26;
                _orderNames[i].fontSizeMax = UiSpace.MinText;
            }

            for (int i = 0; i < MaxChoices; i++) _rows[i] = BuildRow(i);

            _outcome = type.Text(_panel, "Outcome", "", TextStyle.Label, Top, Vector2.zero, new Vector2(TextWidth, 44));
            _result = type.Text(_panel, "Result", "", TextStyle.Lore, Top, Vector2.zero, new Vector2(TextWidth, 100));
            TextPipe.On(_result).Tied = true;
            _result.color = TypeKit.Ivory;
            _result.lineSpacing = 6f;
            for (int i = 0; i < MaxChanges; i++)
            {
                _changes[i] = chrome.Chip(_panel, "Change" + i, "", IconId.Star, UiColors.Gold, Top, Vector2.zero, 60f);
                _changes[i].gameObject.SetActive(false);
            }

            _continue = chrome.Button(_panel, "Continue", "CONTINUE", Top, Vector2.zero, new Vector2(700, 130), ButtonKind.Primary, TapContinue, IconId.Descend);
        }

        private ChoiceRow BuildRow(int index)
        {
            var chrome = Ui.Chrome;
            var type = Ui.Type;
            var row = new ChoiceRow();
            row.Rect = chrome.Panel(_panel, "Choice" + index, Top, Vector2.zero, new Vector2(RowWidth, 170), PanelStyle.Row);
            row.Group = row.Rect.gameObject.AddComponent<CanvasGroup>();

            // The whole row is the button: a finger does not have to find the label.
            var hit = row.Rect.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            hit.raycastTarget = true;
            var button = row.Rect.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = hit;
            button.onClick.AddListener(() => Tap(index));
            row.Rect.gameObject.AddComponent<PressFeedback>();

            var edge = chrome.Sprite(row.Rect, "Edge", UiArt.FillSmall, new Vector2(0, 0.5f), new Vector2(7, 0), new Vector2(8, 0), UiColors.Gold.WithAlpha(0.8f), true);
            edge.rectTransform.anchorMin = new Vector2(0, 0);
            edge.rectTransform.anchorMax = new Vector2(0, 1);
            edge.rectTransform.offsetMin = new Vector2(6, 14);
            edge.rectTransform.offsetMax = new Vector2(12, -14);
            row.Edge = edge;

            row.Label = type.Text(row.Rect, "Label", "", TextStyle.Subheading, new Vector2(0, 1), new Vector2(RowPad + 240, -50), new Vector2(480, 60), TextAlignmentOptions.Left);
            row.Label.color = TypeKit.Ivory;
            row.Label.textWrappingMode = TextWrappingModes.NoWrap;
            row.Label.enableAutoSizing = true;
            row.Label.fontSizeMin = 30;
            row.Label.fontSizeMax = 46;
            row.Tag = type.Text(row.Rect, "Tag", "", TextStyle.Label, new Vector2(1, 1), new Vector2(-RowPad - TagWidth * 0.5f, -50), new Vector2(TagWidth, 76), TextAlignmentOptions.Right);
            // The odds or the reason: two short lines rather than one small one.
            row.Tag.characterSpacing = 1f;
            row.Tag.lineSpacing = -14f;
            row.Tag.enableAutoSizing = true;
            row.Tag.fontSizeMin = 27;
            row.Tag.fontSizeMax = UiSpace.MinText;
            row.Lock = chrome.Icon(row.Rect, "Lock", IconId.Lock, new Vector2(1, 1), new Vector2(-RowPad - 19, -50), 38f, UiColors.Danger);
            row.Stakes = type.Text(row.Rect, "Stakes", "", TextStyle.Caption, new Vector2(0.5f, 1), Vector2.zero, new Vector2(RowWidth - RowPad * 2f, 40), TextAlignmentOptions.TopLeft);
            row.Stakes.color = TypeKit.Parchment;
            row.Stakes.lineSpacing = 4f;
            return row;
        }

        /// <summary>Puts the card up with its choices.</summary>
        public void Show(DenEvent card)
        {
            if (card == null) return;
            // The card is built hidden: its labels have to be awake before they can be measured.
            Root.gameObject.SetActive(true);
            EventId = card.Id;
            Title = card.Title;
            ChoiceCount = Mathf.Min(MaxChoices, card.Options.Count);
            ShowingResult = false;
            ResultText = null;
            _changeTexts.Clear();

            float y = Header(card);
            _story.gameObject.SetActive(true);
            _story.text = string.Join("\n", card.Story);
            y = Place(_story, y, 26f);
            y = Orders(card, y);

            for (int i = 0; i < MaxChoices; i++)
            {
                var row = _rows[i];
                bool on = i < ChoiceCount;
                row.Rect.gameObject.SetActive(on);
                if (!on) continue;
                var option = card.Options[i];
                row.LabelText = option.Label;
                row.StakesText = option.Stakes;
                row.Locked = option.Locked;
                row.Label.text = option.Label;
                row.Stakes.text = option.Stakes;
                bool locked = !option.Available;
                row.Lock.gameObject.SetActive(locked);
                // The lock sits at the row's end; the reason is written to its left.
                row.Tag.rectTransform.anchoredPosition = new Vector2(-RowPad - TagWidth * 0.5f - (locked ? 50f : 0f), -50);
                if (locked)
                {
                    row.Tag.text = option.Locked;
                    row.Tag.color = Color.Lerp(UiColors.Danger, Color.white, 0.25f);
                }
                else if (option.Info.IsRisky)
                {
                    row.Tag.text = option.Info.Odds + "% CHANCE";
                    row.Tag.color = UiColors.Gold;
                }
                else
                {
                    row.Tag.text = string.Empty;
                }

                float stakes = TextPipe.Preferred(row.Stakes, option.Stakes, RowWidth - RowPad * 2f, 0f).y;
                float height = Mathf.Max(150f, 92f + stakes + 26f);
                row.Rect.sizeDelta = new Vector2(RowWidth, height);
                row.Stakes.rectTransform.sizeDelta = new Vector2(RowWidth - RowPad * 2f, stakes);
                row.Stakes.rectTransform.anchoredPosition = new Vector2(0, -92f - stakes * 0.5f);
                var at = new Vector2(0, -(y + height * 0.5f));
                row.Rect.anchoredPosition = at;
                // A choice that cannot be taken goes quiet, but its reason stays easy to read.
                float alpha = locked ? 0.85f : 1f;
                row.Label.color = locked ? TypeKit.Faint : TypeKit.Ivory;
                row.Stakes.color = locked ? TypeKit.Faint : TypeKit.Parchment;
                row.Edge.color = locked ? TypeKit.Faint.WithAlpha(0.35f) : UiColors.Gold.WithAlpha(0.8f);
                row.Group.alpha = alpha;
                Motion.Fade(row.Group, 0f, alpha, 0.24f, Ease.OutCubic, 0.12f + i * 0.08f);
                y += height + 16f;
            }

            _outcome.gameObject.SetActive(false);
            _result.gameObject.SetActive(false);
            for (int i = 0; i < MaxChanges; i++) _changes[i].gameObject.SetActive(false);
            _continue.gameObject.SetActive(false);

            Resize(y + 28f);
            for (int i = 0; i < ChoiceCount; i++)
            {
                var at = _rows[i].Rect.anchoredPosition;
                Motion.Move(_rows[i].Rect, at + new Vector2(0, -40f), at, 0.3f, Ease.OutCubic, 0.12f + i * 0.08f);
            }

            Show();
            Motion.Move(_panel, new Vector2(0, -70), new Vector2(0, 20), 0.4f, Ease.OutBackSoft);
            MagicText.On(_title).SpellIn(0.035f, true);
            Ui.Play(UiCue.Reveal);
            // A finger is not faster than the eye: no choice takes a tap before the title is written in
            // and every row has faded in, so a quick tap cannot pick an option nobody has read.
            float rowsIn = 0.12f + Mathf.Max(0, ChoiceCount - 1) * 0.08f + 0.24f;
            ChoicesReadyAt = Time.unscaledTime + Mathf.Max(rowsIn, (card.Title ?? string.Empty).Length * 0.035f) + 0.05f;
        }

        /// <summary>When the choices start taking taps (unscaled time); see <see cref="Show(DenEvent)"/>.</summary>
        public float ChoicesReadyAt { get; private set; }

        /// <summary>When CONTINUE starts taking taps: the result is up and has been seen for a moment.</summary>
        public float ContinueReadyAt { get; private set; }

        /// <summary>True once a tap on a choice counts.</summary>
        public bool ChoicesReady => Visible && !ShowingResult && Time.unscaledTime >= ChoicesReadyAt;

        /// <summary>A finger on a choice row: ignored while the card is still being written in.</summary>
        public void Tap(int choice)
        {
            if (!ChoicesReady) return;
            Press(choice);
        }

        /// <summary>A finger on CONTINUE: ignored for a moment after the result turns over, so the tap that chose does not skip it.</summary>
        public void TapContinue()
        {
            if (!Visible || !ShowingResult || Time.unscaledTime < ContinueReadyAt) return;
            Continued?.Invoke();
        }

        /// <summary>Turns the card over to what the choice did. CONTINUE takes it down.</summary>
        public void ShowResult(DenEvent card, DenEventResult result)
        {
            if (card == null || result == null) return;
            bool wasUp = Visible;
            Root.gameObject.SetActive(true);
            EventId = card.Id;
            Title = card.Title;
            ShowingResult = true;
            ResultText = result.Text;
            _changeTexts.Clear();
            for (int i = 0; i < result.Changes.Count; i++) _changeTexts.Add(result.Changes[i]);

            for (int i = 0; i < MaxChoices; i++) _rows[i].Rect.gameObject.SetActive(false);
            _story.gameObject.SetActive(false);

            float y = Header(card);
            string chosen = result.Choice >= 0 && result.Choice < card.Options.Count ? card.Options[result.Choice].Label : string.Empty;
            _outcome.gameObject.SetActive(true);
            if (result.Risky)
            {
                var tint = result.Won ? UiColors.Heal : UiColors.Danger;
                _outcome.text = chosen.ToUpperInvariant() + "  ·  " + (result.Won ? "IT WORKED" : "IT WENT WRONG");
                _outcome.color = tint;
            }
            else
            {
                _outcome.text = chosen.ToUpperInvariant();
                _outcome.color = UiColors.Gold.WithAlpha(0.85f);
            }

            y = Place(_outcome, y, 14f);
            _result.gameObject.SetActive(true);
            _result.text = result.Text ?? string.Empty;
            y = Place(_result, y, 26f);

            // A sworn vow stays in sight: the orders are what the player has to remember.
            if (card.Vow != null && result.Choice == 0) y = Orders(card, y);
            else _orders.gameObject.SetActive(false);

            for (int i = 0; i < MaxChanges; i++)
            {
                bool on = i < _changeTexts.Count;
                _changes[i].gameObject.SetActive(on);
                if (!on) continue;
                string text = _changeTexts[i];
                Ui.Chrome.SetChip(_changes[i], text, ChangeIcon(text), ChangeColor(text));
                _changes[i].anchoredPosition = new Vector2(0, -(y + 30f));
                var group = _changes[i].GetComponent<CanvasGroup>();
                if (group == null) group = _changes[i].gameObject.AddComponent<CanvasGroup>();
                Motion.PopIn(_changes[i], group, 0.18f + i * 0.09f);
                y += 72f;
            }

            if (_changeTexts.Count > 0) y += 14f;
            _continue.gameObject.SetActive(true);
            _continue.Rect.anchoredPosition = new Vector2(0, -(y + 65f));
            _continue.SetLabel("CONTINUE"); // built hidden: the icon is placed again now that the label can be measured
            y += 130f;

            Resize(y + 40f);
            ContinueReadyAt = Time.unscaledTime + 0.45f;
            if (!wasUp) Show();
            Motion.Punch(_panel, 0.04f, 0.24f);
            Ui.Play(result.Risky ? (result.Won ? UiCue.Unlock : UiCue.Deny) : result.Gold > 0 ? UiCue.Coin : UiCue.Tab);
        }

        /// <summary>Takes the card down.</summary>
        public void Close()
        {
            EventId = null;
            ChoiceCount = 0;
            ShowingResult = false;
            Hide();
        }

        /// <summary>A tap on a choice (the buttons, the keyboard, tests). A locked one shakes and says why.</summary>
        public void Press(int choice)
        {
            if (!Visible || ShowingResult || !InRange(choice)) return;
            var row = _rows[choice];
            if (row.Locked != null)
            {
                Motion.Shake(row.Rect, 12f, 0.34f);
                Ui.Deny(row.Locked);
                return;
            }

            Ui.Play(UiCue.Click);
            Chosen?.Invoke(choice);
        }

        /// <summary>A tap on CONTINUE.</summary>
        public void PressContinue()
        {
            if (Visible && ShowingResult) Continued?.Invoke();
        }

        /// <summary>Art, kicker, title and divider; returns where the next thing goes, measured down from the card's top.</summary>
        private float Header(DenEvent card)
        {
            if (_artOf != card.Id)
            {
                _artOf = card.Id;
                DenScenes.Event(_art, card.Id);
            }

            float y = ArtTop + LeastArt + 20f;
            _kicker.text = "DEN EVENT  ·  FLOOR " + card.Floor;
            _kicker.rectTransform.anchoredPosition = new Vector2(0, -(y + 20f));
            y += 44f;
            _title.text = card.Title.ToUpperInvariant();
            _title.rectTransform.anchoredPosition = new Vector2(0, -(y + 40f));
            y += 86f;
            _divider.rectTransform.anchoredPosition = new Vector2(0, -y);
            return y + 22f;
        }

        private float Orders(DenEvent card, float y)
        {
            bool on = card.Vow != null;
            _orders.gameObject.SetActive(on);
            if (!on) return y;
            for (int i = 0; i < _orderNames.Length; i++)
                _orderNames[i].text = i < card.Vow.Deeds.Count ? DenVow.NameOf(card.Vow.Deeds[i]) : string.Empty;
            _orders.anchoredPosition = new Vector2(0, -(y + 52f));
            return y + 104f + 22f;
        }

        /// <summary>Sizes a wrapped label to its text and puts it at <paramref name="y"/>; returns the y under it.</summary>
        private static float Place(TextMeshProUGUI label, float y, float gap)
        {
            float height = TextPipe.Preferred(label, label.text, TextWidth, 0f).y;
            label.rectTransform.sizeDelta = new Vector2(TextWidth, height);
            label.rectTransform.anchoredPosition = new Vector2(0, -(y + height * 0.5f));
            return y + height + gap;
        }

        /// <summary>
        /// Everything was laid out under the lowest picture. Whatever height the screen still has goes
        /// to the picture, and the words move down under it.
        /// </summary>
        private void Resize(float height)
        {
            float room = Root.rect.height - 150f - height;
            float more = Mathf.Clamp(room, 0f, MostArt - LeastArt);
            _art.Rect.sizeDelta = new Vector2(ArtWidth, LeastArt + more);
            _art.Rect.anchoredPosition = new Vector2(0f, -(ArtTop + (LeastArt + more) * 0.5f));
            _panel.sizeDelta = new Vector2(CardWidth, height + more);
            var down = new Vector2(0f, -more);
            _kicker.rectTransform.anchoredPosition += down;
            _title.rectTransform.anchoredPosition += down;
            _divider.rectTransform.anchoredPosition += down;
            _story.rectTransform.anchoredPosition += down;
            _orders.anchoredPosition += down;
            foreach (var row in _rows) row.Rect.anchoredPosition += down;
            _outcome.rectTransform.anchoredPosition += down;
            _result.rectTransform.anchoredPosition += down;
            foreach (var change in _changes) change.anchoredPosition += down;
            _continue.Rect.anchoredPosition += down;
        }

        private static IconId ChangeIcon(string change)
        {
            string text = change.ToLowerInvariant();
            if (text.Contains("gold")) return IconId.Coin;
            if (text.Contains("potion")) return IconId.Flask;
            if (text.Contains("hp")) return IconId.Heart;
            if (text.Contains("focus")) return IconId.Focus;
            if (text.Contains("gate") || text.Contains("escape")) return IconId.Lock;
            if (text.Contains("meaner") || text.Contains("harder") || text.Contains("shade")) return IconId.Skull;
            return IconId.Star;
        }

        private static Color ChangeColor(string change)
        {
            string text = change.ToLowerInvariant();
            if (text.StartsWith("-") || text.StartsWith("lose") || text.StartsWith("no ") || text.Contains("meaner") || text.Contains("harder")) return UiColors.Danger;
            if (text.Contains("hp") || text.Contains("potion")) return UiColors.Heal;
            if (text.Contains("focus")) return UiColors.Magic;
            return UiColors.Gold;
        }
    }
}
