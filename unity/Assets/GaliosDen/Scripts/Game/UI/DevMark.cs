using TMPro;
using UnityEngine;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// Developer mode's small "DEV" mark (<c>?dev=1</c>): always on top, never
    /// in the way of a tap, so screenshots of the developer house are told
    /// apart. A tool label: English only and never translated, like the
    /// <c>gfx=info</c> line (docs/LOCALIZATION.md).
    /// </summary>
    public static class DevMark
    {
        public const string Text = "DEV";

        public static TextMeshProUGUI Create(UiKit ui, Transform root)
        {
            var holder = UiKit.Stretch(root, "Dev mark");
            SafeAreaFitter.Fit(holder);
            var canvas = holder.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 30000;
            var label = ui.Label(holder, "Dev label", Text, 30f, new Color(1f, 0.86f, 0.35f, 0.55f),
                new Vector2(0f, 0f), new Vector2(58f, 26f), new Vector2(110f, 44f), TextAlignmentOptions.Center, bold: true, outline: 0.2f);
            TextPipe.Keep(label);
            holder.SetAsLastSibling();
            return label;
        }
    }
}
