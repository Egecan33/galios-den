using GaliosDen.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.Challenges
{
    /// <summary>Small builders the challenge views share, so every view's parts look and batch the same.</summary>
    public static class Draw
    {
        /// <summary>
        /// The display face for verbs and judgements (Cinzel in DESIGN). Null
        /// uses the interface font; the integration sets it once the font
        /// asset ships.
        /// </summary>
        public static TMP_FontAsset DisplayFont { get; set; }

        /// <summary>The interface face for rule lines and captions (Inter SemiBold in DESIGN). Null uses the kit's own font.</summary>
        public static TMP_FontAsset TextFont { get; set; }

        private static Material _displayInk;
        private static Material _textInk;

        /// <summary>
        /// The lettering's material: a dark plum outline outside the letters
        /// (the face is dilated by the outline's width, so thin strokes keep
        /// their weight) over a soft dark shade. One per font, shared by every label.
        /// </summary>
        private static Material Ink(ref Material cached, TMP_FontAsset font, float outline, float shade)
        {
            if (cached != null) return cached;
            var art = Resources.Load<TypeArt>("TypeArt");
            if (art == null || art.glow == null) return null;
            var source = font.material;
            var ink = new Material(art.glow) { name = font.name + "-ink" };
            ink.SetTexture(ShaderUtilities.ID_MainTex, source.GetTexture(ShaderUtilities.ID_MainTex));
            ink.SetFloat(ShaderUtilities.ID_TextureWidth, source.GetFloat(ShaderUtilities.ID_TextureWidth));
            ink.SetFloat(ShaderUtilities.ID_TextureHeight, source.GetFloat(ShaderUtilities.ID_TextureHeight));
            ink.SetFloat(ShaderUtilities.ID_GradientScale, source.GetFloat(ShaderUtilities.ID_GradientScale));
            ink.SetFloat(ShaderUtilities.ID_WeightNormal, source.GetFloat(ShaderUtilities.ID_WeightNormal));
            ink.SetFloat(ShaderUtilities.ID_WeightBold, source.GetFloat(ShaderUtilities.ID_WeightBold));
            ink.SetFloat(ShaderUtilities.ID_FaceDilate, outline);
            ink.SetFloat(ShaderUtilities.ID_OutlineWidth, outline);
            ink.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0.085f, 0.035f, 0.12f, 1f));
            ink.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0.03f, 0.01f, 0.05f, shade));
            ink.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.35f);
            ink.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.4f);
            ink.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f);
            ink.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.5f);
            ink.EnableKeyword("OUTLINE_ON");
            ink.EnableKeyword("UNDERLAY_ON");
            cached = ink;
            return ink;
        }

        public static RectTransform Group(Transform parent, string name, Vector2 position = default) =>
            UiKit.Rect(parent, name, new Vector2(0.5f, 0.5f), position, Vector2.zero);

        public static Image Image(Transform parent, string name, Sprite sprite, Color color, Vector2 position, Vector2 size)
        {
            var rt = UiKit.Rect(parent, name, new Vector2(0.5f, 0.5f), position, size);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static Image Sliced(Transform parent, string name, Color color, Vector2 position, Vector2 size)
        {
            var image = Image(parent, name, ChallengeSprites.Rounded, color, position, size);
            image.type = UnityEngine.UI.Image.Type.Sliced;
            return image;
        }

        public static ArcGraphic Arc(Transform parent, string name, float radius, float thickness, Color color)
        {
            var rt = UiKit.Rect(parent, name, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(radius * 2f, radius * 2f));
            rt.gameObject.AddComponent<CanvasRenderer>();
            var arc = rt.gameObject.AddComponent<ArcGraphic>();
            arc.raycastTarget = false;
            arc.Radius = radius;
            arc.Thickness = thickness;
            arc.color = color;
            return arc;
        }

        public static LineGraphic Line(Transform parent, string name, float width, Color color, int capacity = 16)
        {
            var rt = UiKit.Rect(parent, name, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rt.gameObject.AddComponent<CanvasRenderer>();
            var line = rt.gameObject.AddComponent<LineGraphic>();
            line.raycastTarget = false;
            line.Width = width;
            line.color = color;
            line.Reserve(capacity);
            return line;
        }

        public static TextMeshProUGUI Text(UiKit ui, Transform parent, string name, string text, float size, Color color,
            Vector2 position, Vector2 box, float outline = 0.2f)
        {
            var label = ui.Label(parent, name, text, size, color, new Vector2(0.5f, 0.5f), position, box, outline: outline);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            if (TextFont != null)
            {
                label.font = TextFont;
                label.fontStyle = FontStyles.Normal;
                var ink = Ink(ref _textInk, TextFont, 0.16f, 0.6f);
                if (ink != null) label.fontSharedMaterial = ink;
            }

            return label;
        }

        /// <summary>Display lettering: the display face, wide tracking, carved capitals.</summary>
        public static TextMeshProUGUI Display(UiKit ui, Transform parent, string name, string text, float size, Vector2 position, Vector2 box)
        {
            var label = Text(ui, parent, name, text, size, Color.white, position, box, 0.24f);
            if (DisplayFont != null)
            {
                // Setting a font puts its bare material back, so the outlined one goes on after it.
                label.font = DisplayFont;
                label.fontStyle = FontStyles.Bold;
                var ink = Ink(ref _displayInk, DisplayFont, 0.22f, 0.7f);
                if (ink != null) label.fontSharedMaterial = ink;
            }

            label.characterSpacing = 4f;
            return label;
        }

        /// <summary>
        /// DESIGN's magic lettering: a vertical gradient from pale gold to deep
        /// amber, kept under a dark outline (from the shared outline material).
        /// </summary>
        public static void GoldFill(TextMeshProUGUI label, ChallengeTheme theme) => Fill(label, theme.GoldPale, theme.GoldDeep);

        public static void Fill(TextMeshProUGUI label, Color top, Color bottom)
        {
            label.color = Color.white;
            label.enableVertexGradient = true;
            label.colorGradient = new VertexGradient(top, top, bottom, bottom);
        }

        public static void Plain(TextMeshProUGUI label, Color color)
        {
            label.enableVertexGradient = false;
            label.color = color;
        }

        public static void Place(Graphic graphic, Vector2 position)
        {
            graphic.rectTransform.anchoredPosition = position;
        }

        public static void Show(Component component, bool visible)
        {
            if (component.gameObject.activeSelf != visible) component.gameObject.SetActive(visible);
        }

        public static void Alpha(Graphic graphic, Color color, float alpha)
        {
            color.a *= alpha;
            graphic.color = color;
        }

        /// <summary>Degrees to rotate an up-pointing arrow so it points the swipe's way.</summary>
        public static float ArrowAngle(Core.Combat.SwipeDirection direction)
        {
            switch (direction)
            {
                case Core.Combat.SwipeDirection.Left: return 90f;
                case Core.Combat.SwipeDirection.Right: return -90f;
                case Core.Combat.SwipeDirection.Down: return 180f;
                default: return 0f;
            }
        }

        public static float EaseOutBack(float x) => Tween.EaseOutBack(Mathf.Clamp01(x));

        public static float EaseOutCubic(float x) => Tween.EaseOutCubic(Mathf.Clamp01(x));
    }
}
