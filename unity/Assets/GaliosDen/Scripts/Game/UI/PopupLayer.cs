using System;
using System.Collections;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>Floating numbers, judgement words, the centre banner and icons flying to the HUD.</summary>
    public sealed class PopupLayer : MonoBehaviour
    {
        private const int FloatPool = 24;

        private struct Floater
        {
            public TextMeshProUGUI Label;
            public Vector2 Start;
            public float Rise;
            public float Life;
            public float Time;
            public bool Live;
        }

        private UiKit _ui;
        private TypeKit _type;
        private RectTransform _root;
        private Camera _camera;
        private readonly Floater[] _floats = new Floater[FloatPool];
        private int _next;

        public bool ReducedMotion { get; set; }

        public static PopupLayer Create(UiKit ui, TypeKit type, Transform parent, Camera camera)
        {
            var root = UiKit.Stretch(parent, "Popups");
            UiKit.SubCanvas(root, false);
            var layer = root.gameObject.AddComponent<PopupLayer>();
            layer._ui = ui;
            layer._type = type;
            layer._root = root;
            layer._camera = camera;
            return layer;
        }

        public Vector2 WorldToCanvas(Vector3 world)
        {
            var screen = _camera.WorldToScreenPoint(world);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screen, CanvasCamera, out var local);
            return local + _root.rect.size * 0.5f; // bottom-left origin
        }

        public Vector2 ScreenOf(RectTransform target)
        {
            var world = target.TransformPoint(target.rect.center);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, RectTransformUtility.WorldToScreenPoint(CanvasCamera, world), CanvasCamera, out var local);
            return local + _root.rect.size * 0.5f;
        }

        private Camera CanvasCamera
        {
            get
            {
                var canvas = _root.GetComponentInParent<Canvas>().rootCanvas;
                return canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            }
        }

        /// <summary>The last floating word or number (tests and the playtest bridge read it).</summary>
        public string LastFloat { get; private set; }

        /// <summary>The last banner's title.</summary>
        public string LastBanner { get; private set; }

        /// <summary>A word or number that pops at a world point and floats up. Labels are pooled.</summary>
        /// <param name="nudge">Canvas pixels added to the start, to set a word beside another one.</param>
        public void Float(string text, Vector3 world, Color color, float size = 64f, float rise = 140f, float life = 0.85f, Vector2 nudge = default)
        {
            LastFloat = text;
            ref var f = ref _floats[_next];
            _next = (_next + 1) % FloatPool;
            if (f.Label == null)
            {
                f.Label = _type.Text(_root, "Float", "", TextStyle.Number, Vector2.zero, Vector2.zero, new Vector2(700, 160));
                // Numbers and judgement words stay under the banners (a boss phase must not be hidden by CRIT or FINISHER).
                f.Label.transform.SetAsFirstSibling();
                f.Label.textWrappingMode = TextWrappingModes.NoWrap;
                _type.Outlined(f.Label);
            }

            var label = f.Label;
            label.gameObject.SetActive(true);
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alpha = 1f;
            f.Start = WorldToCanvas(world) + nudge + new Vector2(UnityEngine.Random.Range(-30f, 30f), 0);
            f.Rise = ReducedMotion ? rise * 0.4f : rise;
            f.Life = life;
            f.Time = 0f;
            f.Live = true;
            label.rectTransform.anchoredPosition = f.Start;
            label.rectTransform.localScale = new Vector3(0.4f, 0.4f, 1f);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < FloatPool; i++)
            {
                ref var f = ref _floats[i];
                if (!f.Live) continue;
                f.Time += dt;
                float k = f.Time / f.Life;
                var rt = f.Label.rectTransform;
                if (k >= 1f)
                {
                    f.Live = false;
                    f.Label.gameObject.SetActive(false);
                    continue;
                }

                float pop = k < 0.15f ? Eases.Apply(Ease.OutBack, k / 0.15f) : 1f;
                float s = Mathf.LerpUnclamped(0.4f, 1f, pop);
                rt.localScale = new Vector3(s, s, 1f);
                rt.anchoredPosition = f.Start + Vector2.up * (f.Rise * Eases.Apply(Ease.OutCubic, k));
                f.Label.alpha = k < 0.7f ? 1f : 1f - (k - 0.7f) / 0.3f;
            }
        }

        /// <summary>A big word in the middle of the screen: FLOOR CLEARED, GALIO AWAKENS...</summary>
        public void Banner(string title, string subtitle, Color color, float hold = 1.2f)
        {
            LastBanner = title;
            var group = UiKit.Rect(_root, "Banner", new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(1080, 320));
            var strip = UiKit.Image(UiKit.Rect(group, "Strip", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500, 420)), UiArt.Glow, new Color(0.03f, 0.02f, 0.06f, 0.88f));
            strip.preserveAspect = false;
            // As wide as the screen allows: a long title in another language shrinks instead of leaving the stage.
            float room = _root.rect.width > 0f ? Mathf.Min(1040f, _root.rect.width - 48f) : 1040f;
            var head = _type.Text(group, "Title", title, TextStyle.Banner, new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(room, 130));
            head.textWrappingMode = TextWrappingModes.NoWrap;
            head.enableAutoSizing = true;
            head.fontSizeMin = 48;
            head.fontSizeMax = 96;
            _type.Tinted(head, color);
            var sub = _type.Text(group, "Subtitle", subtitle ?? "", TextStyle.LoreItalic, new Vector2(0.5f, 0.5f), new Vector2(0, -62), new Vector2(room, 70));
            sub.color = TypeKit.Ivory;
            _type.Shaded(sub);
            MagicText.On(head).SpellIn(0.04f, !ReducedMotion, 8f, 0.3f);
            StartCoroutine(BannerRoutine(group, strip, head, sub, hold));
        }

        private IEnumerator BannerRoutine(RectTransform group, Image strip, TextMeshProUGUI head, TextMeshProUGUI sub, float hold)
        {
            yield return Tween.Run(0.25f, t => group.localScale = new Vector3(1, Mathf.LerpUnclamped(0f, 1f, t), 1), Tween.EaseOutBack);
            yield return new WaitForSecondsRealtime(hold);
            yield return Tween.Run(0.25f, t =>
            {
                float a = 1 - t;
                head.alpha = a;
                sub.alpha = a;
                strip.color = strip.color.WithAlpha(0.88f * a);
            });
            Destroy(group.gameObject);
        }

        /// <summary>Icons fly from a world point to a HUD element; each arrival calls back.</summary>
        public void Fly(Sprite icon, Vector3 fromWorld, RectTransform to, int count, Action onArrive)
        {
            var from = WorldToCanvas(fromWorld);
            for (int i = 0; i < count; i++)
            {
                var rt = UiKit.Rect(_root, "Flyer", Vector2.zero, from, new Vector2(70, 70));
                UiKit.Image(rt, icon, Color.white);
                StartCoroutine(FlyRoutine(rt, from, to, i * 0.05f, onArrive));
            }
        }

        private IEnumerator FlyRoutine(RectTransform rt, Vector2 from, RectTransform to, float delay, Action onArrive)
        {
            rt.localScale = Vector3.zero;
            yield return new WaitForSecondsRealtime(delay);
            var scatter = from + UnityEngine.Random.insideUnitCircle * 140f;
            yield return Tween.Run(0.22f, t =>
            {
                rt.anchoredPosition = Vector2.Lerp(from, scatter, t);
                rt.localScale = Vector3.one * t;
            });
            var start = rt.anchoredPosition;
            yield return Tween.Run(0.45f, t =>
            {
                var target = ScreenOf(to);
                var control = (start + target) * 0.5f + Vector2.left * 160f;
                rt.anchoredPosition = Vector2.Lerp(Vector2.Lerp(start, control, t), Vector2.Lerp(control, target, t), t);
                rt.localScale = Vector3.one * Mathf.Lerp(1f, 0.6f, t);
            }, x => x * x);
            onArrive?.Invoke();
            Destroy(rt.gameObject);
        }
    }
}
