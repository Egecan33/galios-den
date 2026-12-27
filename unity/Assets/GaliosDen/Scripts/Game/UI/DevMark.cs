using GaliosDen.Core.Meta;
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

        /// <summary>The half-built developer house's mark (<c>?dev=2</c>), fainter than <see cref="Text"/>.</summary>
        public const string HalfText = "DEV 2";

        public static string TextFor(DevPreset preset) => preset == DevPreset.Half ? HalfText : Text;

        public static TextMeshProUGUI Create(UiKit ui, Transform root, DevPreset preset = DevPreset.Maxed)
        {
            var holder = UiKit.Stretch(root, "Dev mark");
            SafeAreaFitter.Fit(holder);
            var canvas = holder.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 30000;
            bool half = preset == DevPreset.Half;
            var label = ui.Label(holder, "Dev label", TextFor(preset), 30f, new Color(1f, 0.86f, 0.35f, half ? 0.4f : 0.55f),
                new Vector2(1f, 0.56f), new Vector2(-50f, 0f), new Vector2(half ? 130f : 100f, 44f), TextAlignmentOptions.Center, bold: true, outline: 0.2f);
            // Upright on the right edge, half way down: clear of the tab bar, the header and the fight's bars.
            label.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            TextPipe.Keep(label);
            holder.SetAsLastSibling();
            return label;
        }
    }
}
