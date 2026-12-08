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
        private UiKit _ui;
        private RectTransform _root;
        private Camera _camera;

        public bool ReducedMotion { get; set; }

        public static PopupLayer Create(UiKit ui, Transform parent, Camera camera)
        {
            var root = UiKit.Stretch(parent, "Popups");
            var layer = root.gameObject.AddComponent<PopupLayer>();
            layer._ui = ui;
            layer._root = root;
            layer._camera = camera;
            return layer;
        }

        public Vector2 WorldToCanvas(Vector3 world)
        {
            var screen = _camera.WorldToScreenPoint(world);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screen, null, out var local);
            return local + _root.rect.size * 0.5f; // bottom-left origin
        }

        public Vector2 ScreenOf(RectTransform target)
        {
            var world = target.TransformPoint(target.rect.center);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, RectTransformUtility.WorldToScreenPoint(null, world), null, out var local);
            return local + _root.rect.size * 0.5f;
        }

        /// <summary>A word or number that pops at a world point and floats up.</summary>
        public void Float(string text, Vector3 world, Color color, float size = 64f, float rise = 140f, float life = 0.85f)
        {
            var label = _ui.Label(_root, "Float", text, size, color, Vector2.zero, WorldToCanvas(world), new Vector2(700, 160), outline: 0.22f);
            StartCoroutine(FloatRoutine(label, rise, life));
        }

        private IEnumerator FloatRoutine(TextMeshProUGUI label, float rise, float life)
        {
            var rt = label.rectTransform;
            var start = rt.anchoredPosition + new Vector2(UnityEngine.Random.Range(-30f, 30f), 0);
            float t = 0;
            while (t < life)
            {
                t += Time.unscaledDeltaTime;
                float k = t / life;
                float pop = k < 0.15f ? Tween.EaseOutBack(k / 0.15f) : 1f;
                rt.localScale = Vector3.one * Mathf.LerpUnclamped(0.4f, 1f, pop);
                rt.anchoredPosition = start + Vector2.up * rise * Tween.EaseOutCubic(k);
                label.alpha = k < 0.7f ? 1f : 1f - (k - 0.7f) / 0.3f;
                yield return null;
            }

            Destroy(rt.gameObject);
        }

        /// <summary>A big word in the middle of the screen: FLOOR CLEARED, GALIO AWAKENS...</summary>
        public void Banner(string title, string subtitle, Color color, float hold = 1.2f)
        {
            var group = UiKit.Rect(_root, "Banner", new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(1080, 320));
            var strip = UiKit.Image(UiKit.Rect(group, "Strip", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200, 260)), SpriteFactory.Rounded(), new Color(0.05f, 0.03f, 0.08f, 0.8f), sliced: true);
            var head = _ui.Label(group, "Title", title, 96, color, new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(1000, 130), outline: 0.2f);
            var sub = _ui.Label(group, "Subtitle", subtitle ?? "", 40, Palette.InkSoft, new Vector2(0.5f, 0.5f), new Vector2(0, -62), new Vector2(1000, 70), outline: 0.2f);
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
                strip.color = strip.color.WithAlpha(0.8f * a);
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
