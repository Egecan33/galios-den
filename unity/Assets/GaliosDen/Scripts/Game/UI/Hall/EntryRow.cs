using TMPro;
using UnityEngine;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// A row for the Codex, Feats and Curses lists: a medallion, a name, a
    /// kicker on the right and a wrapped line of effect text. Height follows
    /// the text so nothing is cut.
    /// </summary>
    public sealed class EntryRow : MonoBehaviour
    {
        public RectTransform Rect { get; private set; }
        public CanvasGroup Group { get; private set; }
        public Medallion Medallion { get; private set; }
        public TextMeshProUGUI Title { get; private set; }
        public TextMeshProUGUI Kicker { get; private set; }
        public TextMeshProUGUI Body { get; private set; }
        public float Y { get; private set; }

        /// <summary>The title as written (for tests, which cannot see the text components).</summary>
        public string TitleText => Title.text;

        /// <summary>The kicker as written.</summary>
        public string KickerText => Kicker.text;

        /// <summary>The body as written, colour tags and all.</summary>
        public string BodyText => Body.text;

        public float Height => Rect.sizeDelta.y;

        /// <summary>Builds a row at <paramref name="y"/> below the top of <paramref name="content"/>; read its height after.</summary>
        public static EntryRow Create(UiContext ui, RectTransform content, float y, IconId icon, Color face, Color ink,
            string title, string kicker, string body, float rightInset = 0f)
        {
            var rt = ui.Chrome.Panel(content, "Entry", new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0, 100), PanelStyle.Row);
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(0.5f, 1f);
            var row = rt.gameObject.AddComponent<EntryRow>();
            row.Rect = rt;
            row.Y = y;
            row.Group = rt.gameObject.AddComponent<CanvasGroup>();

            // The sheet's body is 980 wide at the 1080 reference; rows stretch wider on wide screens.
            const float width = 972f;
            float textX = 128f;
            float textWidth = width - textX - 28f - rightInset;
            var left = new Vector2(0, 1);

            row.Title = ui.Type.Text(rt, "Title", title, TextStyle.BodyStrong, left, new Vector2(textX, -22), new Vector2(textWidth, 44), TextAlignmentOptions.Left);
            row.Title.rectTransform.pivot = new Vector2(0, 1);
            row.Title.enableAutoSizing = true;
            row.Title.fontSizeMin = UiSpace.MinText;
            row.Title.fontSizeMax = 36;
            row.Title.textWrappingMode = TextWrappingModes.NoWrap;
            row.Title.overflowMode = TextOverflowModes.Ellipsis;

            row.Kicker = ui.Type.Text(rt, "Kicker", kicker ?? string.Empty, TextStyle.Label, new Vector2(1, 1), new Vector2(-28 - rightInset, -27), new Vector2(420, 36), TextAlignmentOptions.Right);
            row.Kicker.rectTransform.pivot = new Vector2(1, 1);
            row.Kicker.fontSize = UiSpace.MinText;
            row.Kicker.characterSpacing = 2f;
            row.Kicker.color = UiColors.Gold;
            row.Kicker.textWrappingMode = TextWrappingModes.NoWrap;

            // The title takes what the kicker leaves on their shared line, so the two never meet.
            float kickerWidth = string.IsNullOrEmpty(kicker) ? 0f : TextPipe.Preferred(row.Kicker, kicker).x + UiSpace.M;
            row.Title.rectTransform.sizeDelta = new Vector2(textWidth - kickerWidth, 44f);

            row.Body = ui.Type.Text(rt, "Body", body ?? string.Empty, TextStyle.Caption, left, new Vector2(textX, -72), new Vector2(textWidth, 40), TextAlignmentOptions.TopLeft);
            row.Body.rectTransform.pivot = new Vector2(0, 1);
            row.Body.fontSize = UiSpace.MinText;
            row.Body.color = TypeKit.Parchment;
            row.Body.rectTransform.sizeDelta = new Vector2(textWidth, 40f);
            float bodyHeight = 0f;
            if (!string.IsNullOrEmpty(body))
            {
                row.Body.ForceMeshUpdate(true);
                bodyHeight = Mathf.Max(row.Body.preferredHeight, TextPipe.Preferred(row.Body, body, textWidth).y);
            }

            row.Body.rectTransform.sizeDelta = new Vector2(textWidth, bodyHeight);

            float height = Mathf.Max(128f, 72f + bodyHeight + 26f);
            rt.sizeDelta = new Vector2(-8, height);
            rt.anchoredPosition = new Vector2(0, -y);
            row.Medallion = ui.Chrome.Medallion(rt, "Icon", left, new Vector2(66, -64), 86, icon, face, ink);
            return row;
        }

        public void Enter(float delay)
        {
            Motion.Fade(Group, 0f, 1f, 0.2f, Ease.OutCubic, delay);
            Motion.Move(Rect, new Vector2(0, -Y - 24), new Vector2(0, -Y), 0.3f, Ease.OutBackSoft, delay);
        }
    }
}
