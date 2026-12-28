using System;
using GaliosDen.Core.Story;
using GaliosDen.Game.Platform;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// A page of the ledger held up to the light: the torn leaf over the dimmed
    /// screen, her words in ink, the drawing under them. A tap anywhere, or the
    /// back key, puts it down. The run summary opens it for the page the
    /// descent turned up; the Codex keeps them all.
    /// </summary>
    public sealed class LedgerSheet : MonoBehaviour
    {
        private UiContext _ui;
        private RectTransform _root;
        private LedgerPaper _paper;
        private CanvasGroup _group;

        public bool Open { get; private set; }

        public LedgerPage Page { get; private set; }

        /// <summary>The leaf: every word must stay on it.</summary>
        public LedgerPaper Paper => _paper;

        public event Action Closed;

        public static LedgerSheet Create(UiContext ui, RectTransform parent)
        {
            var root = UiKit.Stretch(parent, "LedgerSheet");
            UiKit.SubCanvas(root, true);
            var sheet = root.gameObject.AddComponent<LedgerSheet>();
            sheet._ui = ui;
            sheet._root = root;
            sheet._group = root.gameObject.AddComponent<CanvasGroup>();
            sheet.Build();
            root.gameObject.SetActive(false);
            BackStack.Register(root, () => sheet.Open, () => sheet.Close());
            return sheet;
        }

        /// <summary>Makes a summary row open the page: the whole row takes the tap and says READ at its end.</summary>
        public static Button Offer(UiContext ui, RectTransform row, Action read)
        {
            var hit = UiKit.Image(UiKit.Rect(row, "Read", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 92f)), null, new Color(0f, 0f, 0f, 0f), false, true);
            var button = hit.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => read());
            var right = new Vector2(1f, 0.5f);
            var pill = ui.Chrome.Sprite(hit.rectTransform, "Pill", UiArt.Pill, right, new Vector2(-104f, 0f), new Vector2(188f, 62f), UiColors.Gold, true);
            var word = ui.Type.Text(pill.transform, "Word", "READ", TextStyle.Label, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(166f, 50f));
            word.color = UiColors.InkDark;
            word.textWrappingMode = TextWrappingModes.NoWrap;
            word.characterSpacing = 4f;
            ui.Type.Fit(word, UiSpace.MinText);

            // The row's own words stop short of it.
            if (row.Find("Text") is RectTransform words)
            {
                words.sizeDelta = new Vector2(640f, words.sizeDelta.y);
                words.anchoredPosition = new Vector2(84f + 320f, 0f);
            }

            return button;
        }

        private void Build()
        {
            var scrim = _ui.Chrome.Scrim(_root, "Scrim", 0.82f);
            var close = scrim.gameObject.AddComponent<Button>();
            close.transition = Selectable.Transition.None;
            close.onClick.AddListener(Close);

            _paper = LedgerPaper.Create(_ui, _root, new Vector2(0.5f, 0.5f));
        }

        public void Show(LedgerPage page)
        {
            if (page == null) return;
            Page = page;
            Open = true;
            _paper.Write(page, true);
            _ui.Play(UiCue.Page);
            _root.gameObject.SetActive(true);
            _root.SetAsLastSibling();

            // On a short screen the leaf is held a little further away.
            float room = _root.rect.height;
            float scale = room > 1f ? Mathf.Min(1f, (room - 120f) / LedgerPaper.Height) : 1f;
            _paper.Rect.localScale = Vector3.one * scale;
            Motion.Kill(_group);
            Motion.Fade(_group, 0f, 1f, 0.22f);
            Motion.Move(_paper.Rect, new Vector2(0f, -60f), Vector2.zero, 0.3f, Ease.OutCubic);
        }

        public void Close() => Close(false);

        public void Close(bool instant)
        {
            if (!Open) return;
            Open = false;
            if (instant) _root.gameObject.SetActive(false);
            else
            {
                _ui.Play(UiCue.Click);
                Motion.Fade(_group, _group.alpha, 0f, 0.16f, Ease.InCubic, 0f, true);
            }

            Closed?.Invoke();
        }

        private void OnDisable()
        {
            if (Open) Close(true);
        }
    }
}
