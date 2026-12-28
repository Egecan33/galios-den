using System;
using System.Collections.Generic;
using GaliosDen.Core.Locale;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The language list, opened from Settings: one round choice per
    /// language the text is offered in, each by its own name, so a player
    /// who cannot read the current language still finds theirs. A choice
    /// takes effect at once: everything on screen, this sheet included,
    /// redraws in the new language.
    /// </summary>
    public sealed class LanguageSheet : MonoBehaviour
    {
        private const float RowStep = 140f;

        /// <summary>The title, the rows and the button: five languages fit the card as drawn, each one after them adds a row.</summary>
        public static readonly float CardHeight = Mathf.Max(1080f, 380f + Loc.Offered.Length * RowStep);

        private UiContext _ui;
        private RectTransform _root;
        private RectTransform _card;
        private CanvasGroup _group;
        private readonly List<(string code, MusicSheet.Radio radio)> _rows = new List<(string, MusicSheet.Radio)>();
        private string _current = Languages.English;

        /// <summary>A language was chosen (its code).</summary>
        public event Action<string> Chosen;

        public bool Open => _root.gameObject.activeSelf;

        public RectTransform Card => _card;

        /// <summary>The marked language.</summary>
        public string Current => _current;

        public static LanguageSheet Create(UiContext ui, RectTransform parent)
        {
            var root = UiKit.Stretch(parent, "Language");
            var sheet = root.gameObject.AddComponent<LanguageSheet>();
            sheet._ui = ui;
            sheet._root = root;
            sheet.Build();
            root.gameObject.SetActive(false);
            return sheet;
        }

        private void Build()
        {
            _group = _root.gameObject.AddComponent<CanvasGroup>();
            var scrim = _ui.Chrome.Scrim(_root, "Scrim", 0.72f);
            var close = scrim.gameObject.AddComponent<Button>();
            close.transition = Selectable.Transition.None;
            close.onClick.AddListener(Close);

            _card = _ui.Chrome.Panel(_root, "Card", new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(1000, CardHeight));
            var block = _card.gameObject.AddComponent<Image>();
            block.color = new Color(0, 0, 0, 0);
            var top = new Vector2(0.5f, 1f);
            var title = _ui.Type.Text(_card, "Title", "LANGUAGE", TextStyle.Subheading, top, new Vector2(0, -66), new Vector2(800, 64));
            _ui.Type.Gold(title, glow: false);
            title.characterSpacing = 6f;
            _ui.Chrome.Divider(_card, top, new Vector2(0, -116), 600f, 0.6f);

            for (int i = 0; i < Loc.Offered.Length; i++)
            {
                string code = Loc.Offered[i];
                var language = Languages.Get(code);
                var radio = MusicSheet.Radio.Create(_ui, _card, "Language " + code, language.NativeName, top,
                    new Vector2(0, -220 - i * RowStep), new Vector2(860, 120), () => Choose(code));

                // A language's own name is the same in every language.
                foreach (var label in radio.GetComponentsInChildren<TMPro.TMP_Text>(true)) TextPipe.Keep(label);
                _rows.Add((code, radio));
            }

            _ui.Chrome.Button(_card, "Close", "DONE", new Vector2(0.5f, 0f), new Vector2(0, 92), new Vector2(520, 112), ButtonKind.Secondary, Close, IconId.Check);
        }

        /// <summary>Opens the list with <paramref name="current"/> marked.</summary>
        public void Show(string current)
        {
            _current = LocTables.TextLanguage(current);
            Mark();
            _root.gameObject.SetActive(true);
            _root.SetAsLastSibling();
            FitCard();
            Motion.Fade(_group, 0f, 1f, 0.2f);
            Motion.Scale(_card, 0.92f, 1f, 0.28f, Ease.OutBack);
        }

        /// <summary>Picks a language (a tap on its row, or a test).</summary>
        public void Choose(string code)
        {
            if (!Loc.IsOffered(code)) return;
            _ui.Play(UiCue.Toggle);
            _current = code;
            Mark();
            Chosen?.Invoke(code);
        }

        public void Close()
        {
            if (!Open) return;
            _ui.Play(UiCue.Click);
            _root.gameObject.SetActive(false);
        }

        private void Mark()
        {
            foreach (var (code, radio) in _rows) radio.Set(code == _current);
        }

        private void FitCard()
        {
            float room = ((RectTransform)_root.parent).rect.height - 60f;
            float scale = room > 0f ? Mathf.Min(1f, room / (CardHeight + 60f)) : 1f;
            _card.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
