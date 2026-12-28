using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// "ABANDON THE DESCENT?": the one question asked before a descent is
    /// dropped, on the Hall's waiting card and on the pause sheet alike. The
    /// safe answer, KEEP IT, is the big gold button; a tap outside, Escape and
    /// Android's back all mean the same no. Nothing is dropped here: the
    /// owner listens to <see cref="Confirmed"/>.
    /// </summary>
    public sealed class AbandonQuestion : MonoBehaviour
    {
        private UiContext _ui;
        private RectTransform _root;
        private RectTransform _card;
        private CanvasGroup _group;
        private TextMeshProUGUI _body;

        /// <summary>The player said yes: drop the descent.</summary>
        public event Action Confirmed;

        /// <summary>True while the question waits for its answer.</summary>
        public bool Asking => _root != null && _root.gameObject.activeSelf;

        /// <summary>The danger answer (tests press it).</summary>
        public CarvedButton YesButton { get; private set; }

        /// <summary>The safe answer (tests press it).</summary>
        public CarvedButton NoButton { get; private set; }

        /// <summary>What the question says will be lost.</summary>
        public string Body => _body.text;

        public static AbandonQuestion Create(UiContext ui, Transform parent)
        {
            var root = UiKit.Stretch(parent, "Abandon descent");
            var question = root.gameObject.AddComponent<AbandonQuestion>();
            question._ui = ui;
            question._root = root;
            question.Build();
            root.gameObject.SetActive(false);
            BackStack.Register(root, () => question.Asking, question.No);
            return question;
        }

        private void Build()
        {
            _group = _root.gameObject.AddComponent<CanvasGroup>();
            var scrim = _ui.Chrome.Scrim(_root, "Scrim", 0.66f);
            var cancel = scrim.gameObject.AddComponent<Button>();
            cancel.transition = Selectable.Transition.None;
            cancel.onClick.AddListener(No);

            _card = _ui.Chrome.Panel(_root, "Card", new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(880, 660));
            var block = _card.gameObject.AddComponent<Image>();
            block.color = new Color(0, 0, 0, 0);
            var top = new Vector2(0.5f, 1f);
            var bottom = new Vector2(0.5f, 0f);
            var title = _ui.Type.Text(_card, "Title", "ABANDON THE DESCENT?", TextStyle.Subheading, top, new Vector2(0, -84), new Vector2(780, 64));
            _ui.Type.Gold(title, glow: false);
            title.characterSpacing = 4f;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.enableAutoSizing = true;
            title.fontSizeMax = title.fontSize;
            title.fontSizeMin = 32;
            _ui.Chrome.Divider(_card, top, new Vector2(0, -136), 520f, 0.6f);
            _body = _ui.Type.Text(_card, "Body", "", TextStyle.Body, top, new Vector2(0, -238), new Vector2(760, 160));
            _body.fontSize = 32;
            _body.color = TypeKit.Parchment;
            YesButton = _ui.Chrome.Button(_card, "Yes", "ABANDON", bottom, new Vector2(0, 258), new Vector2(600, 124), ButtonKind.Danger, Yes, IconId.Close);
            NoButton = _ui.Chrome.Button(_card, "No", "KEEP IT", bottom, new Vector2(0, 114), new Vector2(600, 124), ButtonKind.Primary, No, IconId.Shield);
        }

        /// <summary>Asks, naming the heir who would come home with nothing (or "The heir" without a name).</summary>
        public void Ask(string heir)
        {
            _ui.Play(UiCue.Click);
            _body.text = (string.IsNullOrEmpty(heir) ? "The heir comes home" : heir + " comes home") + " with nothing.\nThe gold and gear found below are lost.";
            _root.gameObject.SetActive(true);
            _root.SetAsLastSibling();
            Motion.Fade(_group, 0f, 1f, 0.16f);
            Motion.Scale(_card, 0.92f, 1f, 0.26f, Ease.OutBack);
        }

        /// <summary>Yes: the question closes and the owner drops the descent.</summary>
        public void Yes()
        {
            if (!Asking) return;
            Dismiss();
            _ui.Play(UiCue.Click);
            Confirmed?.Invoke();
        }

        /// <summary>No, by KEEP IT, a tap outside or Back: nothing changes.</summary>
        public void No()
        {
            if (!Asking) return;
            _ui.Play(UiCue.Click);
            Dismiss();
        }

        /// <summary>Takes the question away without an answer (what it asked about is gone, or its screen opens anew).</summary>
        public void Dismiss()
        {
            if (_root != null) _root.gameObject.SetActive(false);
        }
    }
}
