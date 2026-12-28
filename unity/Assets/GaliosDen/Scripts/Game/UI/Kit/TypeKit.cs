using System.Collections.Generic;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace GaliosDen.Game.UI
{
    /// <summary>The type scale from DESIGN, at the 1080 x 1920 reference (2x the design's points).</summary>
    public enum TextStyle
    {
        /// <summary>Cinzel 132, gold with glow: the game's name, the big moments.</summary>
        Title,

        /// <summary>Cinzel 88, gold with glow: banners, ESCAPED, FALLEN.</summary>
        Banner,

        /// <summary>Cinzel 60: screen and card headings, heir names on cards.</summary>
        Heading,

        /// <summary>Cinzel 44: section titles, names in lists.</summary>
        Subheading,

        /// <summary>Inter 38: effect text in cards.</summary>
        Body,

        /// <summary>Inter SemiBold 38.</summary>
        BodyStrong,

        /// <summary>Inter 30: captions and hints.</summary>
        Caption,

        /// <summary>Inter SemiBold 28, spaced capitals: small labels and kickers.</summary>
        Label,

        /// <summary>Inter SemiBold 40: secondary buttons.</summary>
        Button,

        /// <summary>Inter Bold 44: counters (HP, gold, Focus).</summary>
        Number,

        /// <summary>IM Fell English 38: stories, inscriptions.</summary>
        Lore,

        /// <summary>IM Fell English Italic 36: fates and quotes.</summary>
        LoreItalic,
    }

    /// <summary>
    /// Fonts, SDF materials and the text factory. Every label in the new UI is
    /// made here so the type stays consistent: one font per role, sizes from
    /// the scale, gold display text with a vertical gradient, a thin dark
    /// outline and a soft warm underlay glow (never a hard drop shadow).
    /// </summary>
    public sealed class TypeKit
    {
        /// <summary>Every character the UI prints, rendered into the atlases at start so the first frame of a screen never hitches.</summary>
        public const string Charset =
            " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~" +
            "·•–—‘’“”…×°←↑→↓" +
            // The letters and marks of the languages the text is offered in (Turkish, German, Spanish, French).
            "ÀÂÆÈÊËÎÏÔŒÙÛŸàâæèêëîïôœùûÿ" +
            "ÇĞİÖŞÜçğıöşüÄäßÁÉÍÑÓÚáéíñóú¿¡„‚«»";

        public static readonly Color GoldTop = Palette.Hex(0xFFF3C4);
        public static readonly Color GoldMid = Palette.Hex(0xF6CF62);
        public static readonly Color GoldBottom = Palette.Hex(0xC98420);
        public static readonly Color Ivory = Palette.Hex(0xF4EAD5);
        public static readonly Color Parchment = Palette.Hex(0xC9BCA5);
        public static readonly Color Faint = Palette.Hex(0x8C8272);

        /// <summary>The smallest size a label may be drawn at: 30 of the 1080 units, about 11 px on a 390 px wide phone.</summary>
        public const float MinSize = 30f;

        private enum Preset
        {
            Plain,
            Outline,
            Glow,
            Shade,
        }

        private readonly TypeArt _art;
        private readonly Dictionary<long, Material> _materials = new Dictionary<long, Material>();

        public TypeKit(TypeArt art, TMP_FontAsset fallback)
        {
            _art = art;
            Fallback = fallback;
            Display = Make(art != null ? art.display : null, 80, 10, 2048, 1024);
            Ui = Make(art != null ? art.ui : null, 56, 7, 1024, 1024);
            UiSemi = Make(art != null ? art.uiSemiBold : null, 56, 7, 1024, 1024);
            UiBold = Make(art != null ? art.uiBold : null, 56, 7, 1024, 1024);
            Lore = Make(art != null ? art.lore : null, 56, 7, 1024, 1024);
            LoreItalic = Make(art != null ? art.loreItalic : null, 56, 7, 1024, 1024);

            Link(Ui, Fallback);
            Link(UiSemi, Fallback);
            Link(UiBold, Fallback);
            Link(Display, UiSemi, Fallback);
            Link(Lore, Ui, Fallback);
            Link(LoreItalic, Ui, Fallback);
            LiningDigits.Use(Ui);
            TextPipe.Display = Display;
        }

        public TMP_FontAsset Display { get; }
        public TMP_FontAsset Ui { get; }
        public TMP_FontAsset UiSemi { get; }
        public TMP_FontAsset UiBold { get; }
        public TMP_FontAsset Lore { get; }
        public TMP_FontAsset LoreItalic { get; }
        public TMP_FontAsset Fallback { get; }

        /// <summary>True when the real families loaded (the TypeArt asset exists); false falls back to TMP's default font.</summary>
        public bool HasFamilies => _art != null && _art.display != null;

        /// <summary>
        /// Renders the charset into every atlas. Call once, behind the opening
        /// fade. <paramref name="extra"/> adds the letters of the game's
        /// language (<c>GameLanguage.Letters</c>), which names and translated
        /// text are written with.
        /// </summary>
        public void Prewarm(string extra = null)
        {
            string characters = string.IsNullOrEmpty(extra) ? Charset : Charset + extra;
            foreach (var font in Families()) Warm(font, characters);
        }

        /// <summary>
        /// Null when every family draws every character of <paramref name="text"/>
        /// with its own glyphs (no fallback font, so no letter changes style
        /// mid-word and no missing-glyph box); otherwise the first failure, as
        /// "font: 'x'". The atlases are dynamic, so asking adds the glyph.
        /// </summary>
        public string Missing(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            foreach (var font in Families())
            {
                if (font == null || font == Fallback) continue;
                foreach (char c in text)
                {
                    if (!font.HasCharacter(c, false, true)) return font.name + ": '" + c + "'";
                }
            }

            return null;
        }

        private TMP_FontAsset[] Families() => new[] { Display, Ui, UiSemi, UiBold, Lore, LoreItalic };

        // ---------- Factory ----------

        public TextMeshProUGUI Text(Transform parent, string name, string text, TextStyle style,
            Vector2 anchor, Vector2 position, Vector2 size, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var rt = UiKit.Rect(parent, name, anchor, position, size);
            var label = rt.gameObject.AddComponent<TextMeshProUGUI>();
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.overflowMode = TextOverflowModes.Overflow;
            label.richText = true;
            label.alignment = align;
            label.lineSpacing = 0f;
            Apply(label, style);
            label.text = text ?? string.Empty;
            return label;
        }

        /// <summary>Stretches a label over its parent with insets (left, bottom, right, top).</summary>
        public TextMeshProUGUI Fill(Transform parent, string name, string text, TextStyle style, Vector4 insets,
            TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var label = Text(parent, name, text, style, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, align);
            var rt = label.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(insets.x, insets.y);
            rt.offsetMax = new Vector2(-insets.z, -insets.w);
            return label;
        }

        public void Apply(TMP_Text label, TextStyle style)
        {
            label.enableVertexGradient = false;
            label.characterSpacing = 0f;
            label.fontStyle = FontStyles.Normal;
            switch (style)
            {
                case TextStyle.Title:
                    Set(label, Display, 132, Ivory, Preset.Glow);
                    label.characterSpacing = 4f;
                    label.fontStyle = FontStyles.Bold;
                    Gold(label);
                    break;
                case TextStyle.Banner:
                    Set(label, Display, 88, Ivory, Preset.Glow);
                    label.characterSpacing = 3f;
                    label.fontStyle = FontStyles.Bold;
                    Gold(label);
                    break;
                case TextStyle.Heading:
                    Set(label, Display, 60, Ivory, Preset.Plain);
                    label.fontStyle = FontStyles.Bold;
                    label.characterSpacing = 1f;
                    break;
                case TextStyle.Subheading:
                    Set(label, Display, 44, Ivory, Preset.Plain);
                    label.fontStyle = FontStyles.Bold;
                    label.characterSpacing = 1f;
                    break;
                case TextStyle.Body:
                    Set(label, Ui, 38, Parchment, Preset.Plain);
                    break;
                case TextStyle.BodyStrong:
                    Set(label, UiSemi, 38, Ivory, Preset.Plain);
                    break;
                case TextStyle.Caption:
                    Set(label, Ui, 30, Parchment, Preset.Plain);
                    break;
                case TextStyle.Label:
                    Set(label, UiSemi, MinSize, Parchment, Preset.Plain);
                    label.characterSpacing = 8f;
                    label.fontStyle = FontStyles.UpperCase;
                    break;
                case TextStyle.Button:
                    Set(label, UiSemi, 40, Ivory, Preset.Plain);
                    label.characterSpacing = 2f;
                    break;
                case TextStyle.Number:
                    Set(label, UiBold, 44, Ivory, Preset.Plain);
                    break;
                case TextStyle.Lore:
                    Set(label, Lore, 38, Parchment, Preset.Plain);
                    break;
                case TextStyle.LoreItalic:
                    Set(label, LoreItalic, 36, Parchment, Preset.Plain);
                    break;
            }

            // IM Fell's figures are old-style: a 0 reads as a small ring and a 1 as a dotless i
            // ("with ○ gold" on the summary). Lore text draws its numbers in the UI face instead.
            // Every label's text also goes through the pipe: the player's language, then the senses.
            TextPipe.On(label).Lining = style == TextStyle.Lore || style == TextStyle.LoreItalic;
        }

        /// <summary>Gold fill: pale gold at the top, deep amber at the bottom, with the warm glow underlay.</summary>
        public void Gold(TMP_Text label, bool glow = true)
        {
            label.color = Color.white;
            label.enableVertexGradient = true;
            label.colorGradient = new VertexGradient(GoldTop, GoldTop, GoldBottom, GoldBottom);
            if (glow) label.fontSharedMaterial = Material(label.font, Preset.Glow);
        }

        /// <summary>A colour fill with a lighter top, for crest-coloured or red display words.</summary>
        public void Tinted(TMP_Text label, Color color, bool glow = true)
        {
            label.color = Color.white;
            label.enableVertexGradient = true;
            label.colorGradient = new VertexGradient(Color.Lerp(color, Color.white, 0.55f), Color.Lerp(color, Color.white, 0.55f),
                Color.Lerp(color, Color.black, 0.15f), Color.Lerp(color, Color.black, 0.15f));
            if (glow) label.fontSharedMaterial = Material(label.font, Preset.Glow);
        }

        /// <summary>Shrinks a label from <paramref name="max"/> to fit its box, never under <see cref="MinSize"/>.</summary>
        public void Fit(TMP_Text label, float max)
        {
            label.enableAutoSizing = true;
            label.fontSizeMin = Mathf.Min(MinSize, max);
            label.fontSizeMax = max;
            label.fontSize = max;
        }

        /// <summary>Plain colour, no gradient (undoes <see cref="Gold"/>).</summary>
        public void Solid(TMP_Text label, Color color)
        {
            label.enableVertexGradient = false;
            label.color = color;
        }

        /// <summary>Thin dark outline: text that floats over the 3D world (HUD, damage numbers).</summary>
        public void Outlined(TMP_Text label) => label.fontSharedMaterial = Material(label.font, Preset.Outline);

        /// <summary>Outline plus a soft dark underlay: HUD text over bright fire and fog.</summary>
        public void Shaded(TMP_Text label) => label.fontSharedMaterial = Material(label.font, Preset.Shade);

        /// <summary>Back to the font's own material (no outline, no glow).</summary>
        public void Plain(TMP_Text label) => label.fontSharedMaterial = label.font.material;

        public void GlowMaterial(TMP_Text label) => label.fontSharedMaterial = Material(label.font, Preset.Glow);

        // ---------- Internals ----------

        private void Set(TMP_Text label, TMP_FontAsset font, float size, Color color, Preset preset)
        {
            label.font = font;
            label.fontSize = size;
            label.color = color;
            label.fontSharedMaterial = Material(font, preset);
        }

        private Material Material(TMP_FontAsset font, Preset preset)
        {
            if (font == null) return null;
            if (preset == Preset.Plain || _art == null || _art.outline == null || _art.glow == null) return font.material;

            long key = ((long)font.GetInstanceID() << 4) | (long)preset;
            if (_materials.TryGetValue(key, out var cached) && cached != null) return cached;

            var source = font.material;
            var material = new Material(preset == Preset.Outline ? _art.outline : _art.glow)
            {
                name = font.name + " " + preset,
            };
            material.SetTexture(ShaderUtilities.ID_MainTex, source.GetTexture(ShaderUtilities.ID_MainTex));
            Copy(source, material, ShaderUtilities.ID_TextureWidth);
            Copy(source, material, ShaderUtilities.ID_TextureHeight);
            Copy(source, material, ShaderUtilities.ID_GradientScale);
            Copy(source, material, ShaderUtilities.ID_WeightNormal);
            Copy(source, material, ShaderUtilities.ID_WeightBold);

            switch (preset)
            {
                // The outline is drawn half inside the letter's edge. Dilating the face by as much puts all of it
                // outside, so thin strokes keep their body and their colour instead of turning grey.
                case Preset.Outline:
                    material.SetFloat(ShaderUtilities.ID_FaceDilate, 0.2f);
                    material.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.2f);
                    material.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0.05f, 0.03f, 0.07f, 1f));
                    material.EnableKeyword("OUTLINE_ON");
                    break;
                case Preset.Glow:
                    material.SetFloat(ShaderUtilities.ID_FaceDilate, 0.08f);
                    material.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.12f);
                    material.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0.17f, 0.08f, 0.02f, 1f));
                    material.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(1f, 0.6f, 0.18f, 0.42f));
                    material.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.8f);
                    material.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.45f);
                    material.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f);
                    material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, 0f);
                    material.EnableKeyword("OUTLINE_ON");
                    material.EnableKeyword("UNDERLAY_ON");
                    break;
                case Preset.Shade:
                    material.SetFloat(ShaderUtilities.ID_FaceDilate, 0.18f);
                    material.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.16f);
                    material.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0.04f, 0.02f, 0.06f, 1f));
                    material.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0f, 0f, 0f, 0.55f));
                    material.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.7f);
                    material.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.3f);
                    material.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.4f);
                    material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.6f);
                    material.EnableKeyword("OUTLINE_ON");
                    material.EnableKeyword("UNDERLAY_ON");
                    break;
            }

            _materials[key] = material;
            return material;
        }

        private static void Copy(Material from, Material to, int id)
        {
            if (from.HasProperty(id) && to.HasProperty(id)) to.SetFloat(id, from.GetFloat(id));
        }

        private TMP_FontAsset Make(Font font, int pointSize, int padding, int width, int height)
        {
            if (font == null) return Fallback;
            var asset = TMP_FontAsset.CreateFontAsset(font, pointSize, padding, GlyphRenderMode.SDFAA, width, height, AtlasPopulationMode.Dynamic, true);
            if (asset == null) return Fallback;
            asset.name = font.name + " SDF";
            return asset;
        }

        private static void Link(TMP_FontAsset font, params TMP_FontAsset[] fallbacks)
        {
            if (font == null) return;
            if (font.fallbackFontAssetTable == null) font.fallbackFontAssetTable = new List<TMP_FontAsset>();
            foreach (var fallback in fallbacks)
            {
                if (fallback == null || fallback == font || font.fallbackFontAssetTable.Contains(fallback)) continue;
                font.fallbackFontAssetTable.Add(fallback);
            }
        }

        private void Warm(TMP_FontAsset font, string characters)
        {
            if (font == null || font == Fallback || font.atlasPopulationMode != AtlasPopulationMode.Dynamic) return;
            font.TryAddCharacters(characters, out string _);
        }
    }
}
