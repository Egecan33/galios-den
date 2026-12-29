using System;
using System.Collections;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// Small factory for uGUI + TextMesh Pro. Screens are built in code, so
    /// layout lives next to the behaviour and the scene file stays empty.
    /// Coordinates are in the 1080 x 1920 reference resolution.
    /// </summary>
    public sealed class UiKit
    {
        private readonly TMP_FontAsset _font;
        private readonly Material _outlineBase;
        private readonly System.Collections.Generic.Dictionary<int, Material> _outlines = new System.Collections.Generic.Dictionary<int, Material>();

        public UiKit(TMP_FontAsset font, Material outlineBase)
        {
            _font = font;
            _outlineBase = outlineBase;
        }

        /// <summary>One shared material per outline width, so labels batch instead of each owning a material.</summary>
        private Material Outline(float width)
        {
            int key = Mathf.RoundToInt(width * 100f);
            if (_outlines.TryGetValue(key, out var material)) return material;
            material = new Material(_outlineBase) { name = "Outline " + key };
            material.SetFloat("_OutlineWidth", width);
            material.SetColor("_OutlineColor", new Color32(20, 12, 30, 255));
            _outlines[key] = material;
            return material;
        }

        public static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Vector2? pivot = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        /// <summary>
        /// Gives a rect its own canvas, so what animates inside it re-batches
        /// alone instead of dirtying the whole screen (static and dynamic UI
        /// split). Interactive canvases get their own raycaster.
        /// </summary>
        public static Canvas SubCanvas(RectTransform rt, bool interactive)
        {
            var canvas = rt.gameObject.GetComponent<Canvas>();
            if (canvas == null) canvas = rt.gameObject.AddComponent<Canvas>();
            if (interactive && rt.gameObject.GetComponent<GraphicRaycaster>() == null) rt.gameObject.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        /// <summary>
        /// Leaves a clear speck in a canvas whose own pictures come and go. A
        /// nested canvas that has drawn something and is then left empty no
        /// longer draws the canvases inside it: a sheet opened there takes
        /// every tap and is not seen. Seen in the browser after the founding
        /// banner had gone.
        /// </summary>
        public static void KeepDrawn(RectTransform canvas)
        {
            var speck = Rect(canvas, "Speck", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4f, 4f)).gameObject.AddComponent<Image>();
            speck.color = Color.clear;
            speck.raycastTarget = false;
            speck.transform.SetAsFirstSibling();
        }

        /// <summary>
        /// A vertical scroll view: a clipped viewport (its own canvas) and a
        /// content rect anchored to the top whose height the caller sets.
        /// </summary>
        public static ScrollRect Scroll(RectTransform parent, string name, Vector4 insets, out RectTransform content)
        {
            var viewport = Stretch(parent, name);
            viewport.offsetMin = new Vector2(insets.x, insets.y);
            viewport.offsetMax = new Vector2(-insets.z, -insets.w);
            viewport.gameObject.AddComponent<RectMask2D>();
            var hit = viewport.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            hit.raycastTarget = true;
            SubCanvas(viewport, true);

            content = Rect(viewport, "Content", new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0, 100), new Vector2(0.5f, 1f));
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.sizeDelta = new Vector2(0, 100);

            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.elasticity = 0.12f;
            scroll.inertia = true;
            scroll.decelerationRate = 0.12f;
            scroll.scrollSensitivity = 36f;
            return scroll;
        }

        public static Image Image(RectTransform rt, Sprite sprite, Color color, bool sliced = false, bool raycast = false)
        {
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.type = sliced ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            image.raycastTarget = raycast;
            image.preserveAspect = !sliced && sprite != null;
            return image;
        }

        public static Image Panel(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color? color = null)
        {
            var rt = Rect(parent, name, anchor, position, size);
            var image = Image(rt, SpriteFactory.Rounded(), color ?? Palette.Panel, sliced: true);
            var outline = rt.gameObject.AddComponent<Outline>();
            outline.effectColor = Palette.PanelEdge;
            outline.effectDistance = new Vector2(3, -3);
            return image;
        }

        public TextMeshProUGUI Label(Transform parent, string name, string text, float size, Color color,
            Vector2 anchor, Vector2 position, Vector2 box, TextAlignmentOptions align = TextAlignmentOptions.Center, bool bold = true, float outline = 0.18f)
        {
            var rt = Rect(parent, name, anchor, position, box);
            var label = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (_font != null) label.font = _font;
            TextPipe.On(label);
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = align;
            label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.raycastTarget = false;
            if (outline > 0 && _outlineBase != null) label.fontSharedMaterial = Outline(outline);

            return label;
        }

        public Button Button(Transform parent, string name, string text, Vector2 anchor, Vector2 position, Vector2 size,
            Color background, Color ink, Action onClick, Sprite icon = null, float fontSize = 54)
        {
            var rt = Rect(parent, name, anchor, position, size);
            var image = Image(rt, SpriteFactory.Rounded(), background, sliced: true, raycast: true);
            var shadow = rt.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, 0.45f);
            shadow.effectDistance = new Vector2(0, -8);
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.disabledColor = new Color(0.45f, 0.45f, 0.5f, 0.75f);
            colors.highlightedColor = new Color(1.05f, 1.05f, 1.05f, 1);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1);
            button.colors = colors;
            button.onClick.AddListener(() => onClick?.Invoke());
            rt.gameObject.AddComponent<PressFeedback>();

            float textX = 0;
            if (icon != null)
            {
                var iconRt = Rect(rt, "Icon", new Vector2(0, 0.5f), new Vector2(size.y * 0.55f, 0), new Vector2(size.y * 0.62f, size.y * 0.62f));
                Image(iconRt, icon, Color.white);
                textX = size.y * 0.3f;
            }

            var label = Label(rt, "Label", text, fontSize, ink, new Vector2(0.5f, 0.5f), new Vector2(textX, 2), new Vector2(size.x - 40 - textX * 2, size.y - 10), outline: 0);
            label.enableAutoSizing = true;
            label.fontSizeMin = 24;
            label.fontSizeMax = fontSize;
            return button;
        }

        /// <summary>A bar with a fill and a lagging "chip" that shows recent damage.</summary>
        public Bar Bar(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color fill)
        {
            var rt = Rect(parent, name, anchor, position, size);
            Image(rt, SpriteFactory.Rounded(18), new Color(0.06f, 0.04f, 0.09f, 0.9f), sliced: true);
            var chip = Image(Inset(rt, "Chip", 6), SpriteFactory.Rounded(14), Color.white, sliced: true);
            var main = Image(Inset(rt, "Fill", 6), SpriteFactory.Rounded(14), fill, sliced: true);
            var bar = rt.gameObject.AddComponent<Bar>();
            bar.Bind(main, chip);
            return bar;
        }

        private static RectTransform Inset(RectTransform parent, string name, float inset)
        {
            var rt = Stretch(parent, name);
            rt.pivot = new Vector2(0, 0.5f); // scale the fill from its left edge
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
            return rt;
        }
    }

    /// <summary>Buttons squash when pressed: the tap is felt before the action happens.</summary>
    public sealed class PressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private float _target = 1f;
        private float _scale = 1f;

        public void OnPointerDown(PointerEventData eventData) => _target = 0.92f;

        public void OnPointerUp(PointerEventData eventData) => _target = 1f;

        public void OnPointerExit(PointerEventData eventData) => _target = 1f;

        private void Update()
        {
            _scale = Mathf.Lerp(_scale, _target, 1f - Mathf.Exp(-30f * Time.unscaledDeltaTime));
            transform.localScale = Vector3.one * _scale;
        }
    }

    /// <summary>A health bar. Fill snaps; the white chip behind it drains after a beat.</summary>
    public sealed class Bar : MonoBehaviour
    {
        private Image _fill;
        private Image _chip;
        private float _value = 1f;
        private float _chipValue = 1f;
        private float _chipDelay;

        public void Bind(Image fill, Image chip)
        {
            _fill = fill;
            _chip = chip;
            Apply();
        }

        public Color FillColor
        {
            set { if (_fill != null) _fill.color = value; }
        }

        public void Set(float value, bool instant = false)
        {
            value = Mathf.Clamp01(value);
            if (value < _value) _chipDelay = 0.35f;
            _value = value;
            if (instant || _chipValue < value) _chipValue = value;
            Apply();
        }

        private void Update()
        {
            _chipDelay -= Time.unscaledDeltaTime;
            if (_chipDelay <= 0 && _chipValue > _value)
            {
                _chipValue = Mathf.MoveTowards(_chipValue, _value, Time.unscaledDeltaTime * 0.8f);
                Apply();
            }
        }

        private void Apply()
        {
            if (_fill == null) return;
            _fill.rectTransform.localScale = new Vector3(Mathf.Max(0.0001f, _value), 1, 1);
            _chip.rectTransform.localScale = new Vector3(Mathf.Max(0.0001f, _chipValue), 1, 1);
            _fill.enabled = _value > 0.001f;
        }
    }

    /// <summary>Coroutine tweens on unscaled time, so menus animate while the game is paused.</summary>
    public static class Tween
    {
        public static IEnumerator Run(float seconds, Action<float> step, Func<float, float> ease = null)
        {
            ease = ease ?? EaseOutCubic;
            float t = 0;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                step(ease(Mathf.Clamp01(t / seconds)));
                yield return null;
            }

            step(1f);
        }

        public static float EaseOutCubic(float x) => 1 - Mathf.Pow(1 - x, 3);

        public static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1;
            return 1 + c3 * Mathf.Pow(x - 1, 3) + c1 * Mathf.Pow(x - 1, 2);
        }

        public static float Linear(float x) => x;
    }
}
