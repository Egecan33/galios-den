using System;
using GaliosDen.Core.Meta;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// Two houses side by side and one question: which of them lives here from
    /// now on. Save backup asks it about a house that came in by a code or a
    /// key, and the cloud save about one played on another device. Nothing
    /// happens before an answer; a tap outside or Back is none.
    /// </summary>
    public sealed class HouseQuestion : MonoBehaviour
    {
        /// <summary>What the question says around the two houses.</summary>
        public struct Words
        {
            public string Title;

            /// <summary>Over the house that would come.</summary>
            public string Comes;

            /// <summary>Over the house that is here.</summary>
            public string Here;

            public string Body;
            public string Take;
            public string Keep;
        }

        private UiContext _ui;
        private RectTransform _root;
        private CanvasGroup _group;
        private TextMeshProUGUI _title;
        private TextMeshProUGUI _comesHeading;
        private TextMeshProUGUI _hereHeading;
        private BackupSheet.HousePlate _comes;
        private BackupSheet.HousePlate _here;
        private TextMeshProUGUI _body;
        private CarvedButton _upper;
        private CarvedButton _gold;
        private bool _goldTakes;
        private Action _take;
        private Action _keep;
        private Action _away;

        public bool Asking => _root.gameObject.activeSelf;

        public RectTransform Card { get; private set; }

        public string Title => _title.text;

        /// <summary>The house that would come, as shown.</summary>
        public BackupSheet.HousePlate Comes => _comes;

        /// <summary>The house that is here, as shown.</summary>
        public BackupSheet.HousePlate Here => _here;

        /// <summary>The gold button takes the other house in (it has more behind it).</summary>
        public bool GoldTakes => _goldTakes;

        /// <summary><paramref name="replaces"/>: the upper button is red, because the house here did not ask to go.</summary>
        public static HouseQuestion Create(UiContext ui, RectTransform parent, string name, bool replaces)
        {
            var root = UiKit.Stretch(parent, name);
            var question = root.gameObject.AddComponent<HouseQuestion>();
            question._ui = ui;
            question._root = root;
            question.Build(replaces);
            root.gameObject.SetActive(false);
            return question;
        }

        private void Build(bool replaces)
        {
            _group = _root.gameObject.AddComponent<CanvasGroup>();
            var scrim = _ui.Chrome.Scrim(_root, "Scrim", 0.8f);
            var away = scrim.gameObject.AddComponent<Button>();
            away.transition = Selectable.Transition.None;
            away.onClick.AddListener(Away);

            var top = new Vector2(0.5f, 1f);
            var bottom = new Vector2(0.5f, 0f);
            Card = _ui.Chrome.Panel(_root, "Card", new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(960, 1150));
            var block = Card.gameObject.AddComponent<Image>();
            block.color = new Color(0, 0, 0, 0);
            _title = _ui.Type.Text(Card, "Title", "", TextStyle.Subheading, top, new Vector2(0, -78), new Vector2(860, 70));
            _ui.Type.Gold(_title, glow: false);
            _title.textWrappingMode = TextWrappingModes.NoWrap;
            _title.enableAutoSizing = true;
            _title.fontSizeMin = UiSpace.MinText;
            _title.fontSizeMax = 46;
            _ui.Chrome.Divider(Card, top, new Vector2(0, -128), 520f, 0.6f);
            _comesHeading = Heading("ComesIn", -174f, UiColors.Heal);
            _comes = BackupSheet.HousePlate.Create(_ui, Card, "Comes", top, new Vector2(0, -276), 860f);
            _hereHeading = Heading("LeavesHere", -392f, replaces ? UiColors.Danger : UiColors.Gold);
            _here = BackupSheet.HousePlate.Create(_ui, Card, "Leaves", top, new Vector2(0, -494), 860f);
            _body = _ui.Type.Text(Card, "Body", "", TextStyle.Body, top, new Vector2(0, -664), new Vector2(840, 168));
            _body.color = TypeKit.Parchment;
            _body.enableAutoSizing = true;
            _body.fontSizeMin = UiSpace.MinText;
            _body.fontSizeMax = 32;
            _body.textWrappingMode = TextWrappingModes.Normal;
            _upper = _ui.Chrome.Button(Card, "Replace", "REPLACE IT", bottom, new Vector2(0, 288), new Vector2(640, 122), replaces ? ButtonKind.Danger : ButtonKind.Secondary, () => Answer(!_goldTakes));
            _gold = _ui.Chrome.Button(Card, "Keep", "KEEP MY HOUSE", bottom, new Vector2(0, 124), new Vector2(640, 128), ButtonKind.Primary, () => Answer(_goldTakes), replaces ? IconId.Shield : (IconId?)null);
        }

        private TextMeshProUGUI Heading(string name, float y, Color color)
        {
            var heading = _ui.Type.Text(Card, name, "", TextStyle.Caption, new Vector2(0.5f, 1f), new Vector2(0, y), new Vector2(840, 42));
            heading.fontSize = UiSpace.MinText;
            heading.color = color;
            heading.characterSpacing = 4f;
            return heading;
        }

        /// <summary>Asks. <paramref name="goldTakes"/> puts the gold on the other house instead of the one here.</summary>
        public void Ask(Words words, HouseCard comes, HouseCard here, bool goldTakes, Action take, Action keep, Action away)
        {
            _ui.Play(UiCue.Click);
            _title.text = words.Title;
            _comesHeading.text = words.Comes;
            _hereHeading.text = words.Here;
            _comes.Show(comes);
            _here.Show(here);
            _body.text = words.Body;
            _goldTakes = goldTakes;
            _gold.SetLabel(goldTakes ? words.Take : words.Keep);
            _upper.SetLabel(goldTakes ? words.Keep : words.Take);
            _take = take;
            _keep = keep;
            _away = away;
            _root.gameObject.SetActive(true);
            _root.SetAsLastSibling();
            BackupSheet.Fit(_root, Card);
            Motion.Fade(_group, 0f, 1f, 0.16f);
        }

        /// <summary>The other house comes in.</summary>
        public void Take() => Answer(true);

        /// <summary>The house here stays.</summary>
        public void Keep() => Answer(false);

        private void Answer(bool take)
        {
            if (!Asking) return;
            _ui.Play(UiCue.Click);
            Close(take ? _take : _keep);
        }

        /// <summary>No answer: a tap outside, or Back.</summary>
        public void Away()
        {
            if (Asking) Close(_away);
        }

        private void Close(Action then)
        {
            _take = _keep = _away = null;
            _root.gameObject.SetActive(false);
            then?.Invoke();
        }

        /// <summary>Takes the question away without telling anybody (its sheet opens anew).</summary>
        public void Dismiss()
        {
            _take = _keep = _away = null;
            _root.gameObject.SetActive(false);
        }
    }
}
