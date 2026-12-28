using System;
using System.Collections;
using System.Collections.Generic;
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

        /// <summary>No floating word comes closer than this to the screen's edge.</summary>
        private const float EdgeMargin = 24f;

        /// <summary>A banner's grow and its fade; its hold sits between them.</summary>
        /// <summary>Where a banner's middle stands, as a share of the screen, and how far its title reaches above that.</summary>
        private const float BannerHeight = 0.62f;
        private const float BannerRoom = 118f;

        private const float BannerGrow = 0.25f;
        private const float BannerFade = 0.25f;

        /// <summary>A banner gives way to a waiting one after this much of its hold, and never sooner than <see cref="BannerReadSeconds"/>.</summary>
        private const float BannerReadShare = 0.6f;
        private const float BannerReadSeconds = 0.9f;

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
        private readonly Queue<BannerLine> _bannerLines = new Queue<BannerLine>();
        private int _bannerTickets;
        private int _bannersGone;
        private RectTransform _bannerUp;

        /// <summary>A banner waiting its turn.</summary>
        private sealed class BannerLine
        {
            public int Ticket;
            public string Title;
            public string Subtitle;
            public Color Color;
            public float Hold;
            public Func<bool> Wanted;
            public Action Shown;

            /// <summary>Unscaled time before which it does not appear.</summary>
            public float From;
        }

        public bool ReducedMotion { get; set; }

        /// <summary>The damage an enemy takes, in lanes of its own.</summary>
        public DamageNumbers Damage { get; private set; }

        public static PopupLayer Create(UiKit ui, TypeKit type, Transform parent, Camera camera)
        {
            var root = UiKit.Stretch(parent, "Popups");
            SafeAreaFitter.FitColumn(root); // no word drifts out of the interface's column on a wide window
            UiKit.SubCanvas(root, false);
            var layer = root.gameObject.AddComponent<PopupLayer>();
            layer._ui = ui;
            layer._type = type;
            layer._root = root;
            layer._camera = camera;
            layer.Damage = DamageNumbers.Create(type, layer, root);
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

        /// <summary>How high the lowest line of <paramref name="label"/> stands on the screen, for a word that must stay under it.</summary>
        public float BottomOf(TMP_Text label)
        {
            if (label == null || !label.isActiveAndEnabled || string.IsNullOrEmpty(label.text)) return 0f;
            var world = label.rectTransform.TransformPoint(label.textBounds.min);
            return _root.InverseTransformPoint(world).y - _root.rect.yMin;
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
        /// <param name="overBanner">Starts no lower than the top of a banner: a boss speaks while its name is up.</param>
        /// <param name="ceiling">Canvas height it never rises past (see <see cref="BottomOf"/>); 0 for none.</param>
        public void Float(string text, Vector3 world, Color color, float size = 64f, float rise = 140f, float life = 0.85f, Vector2 nudge = default, bool overBanner = false, float ceiling = 0f)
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
            f.Rise = ReducedMotion ? rise * 0.4f : rise;
            var start = WorldToCanvas(world) + nudge + new Vector2(UnityEngine.Random.Range(-30f, 30f), 0);
            if (overBanner) start.y = Mathf.Max(start.y, _root.rect.height * BannerHeight + BannerRoom + size * 0.5f);
            if (ceiling > 0f) start.y = Mathf.Min(start.y, ceiling - f.Rise - size * 0.7f);
            f.Start = KeepInside(label, start, f.Rise);
            f.Life = life;
            f.Time = 0f;
            f.Live = true;
            label.rectTransform.anchoredPosition = f.Start;
            label.rectTransform.localScale = new Vector3(0.4f, 0.4f, 1f);
        }

        /// <summary>
        /// Slides a word in so no letter leaves the screen on its way up; one wider than the screen shrinks to fit
        /// (a blow on a foe at the side, a long item name in another language).
        /// </summary>
        private Vector2 KeepInside(TextMeshProUGUI label, Vector2 start, float rise)
        {
            var screen = _root.rect.size;
            float room = screen.x - 2f * EdgeMargin;
            if (room <= 0f) return start;
            var size = TextPipe.Preferred(label, label.text);
            if (size.x > room)
            {
                label.fontSize *= room / size.x;
                size *= room / size.x;
            }

            float half = size.x * 0.5f + EdgeMargin;
            float tall = size.y * 0.5f;
            start.x = Mathf.Clamp(start.x, half, screen.x - half);
            start.y = Mathf.Min(start.y, screen.y - tall - rise);
            return start;
        }

        private void Update()
        {
            if (_bannerUp == null && _bannerLines.Count > 0) NextBanner();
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

        /// <summary>
        /// A big word in the middle of the screen: FLOOR CLEARED, GALIO AWAKENS... One at a time: a banner asked for
        /// while another is up waits for it, and the one that is up gives way as soon as it could be read.
        /// </summary>
        /// <param name="wanted">Asked when its turn comes: false drops it (its run is over, its boss already fell).</param>
        /// <param name="shown">Called as it appears, for a sound of its own.</param>
        /// <param name="delay">Seconds before it may appear: the word of the last blow is read first.</param>
        /// <returns>A ticket for <see cref="BannerGone"/>.</returns>
        public int Banner(string title, string subtitle, Color color, float hold = 1.2f, Func<bool> wanted = null, Action shown = null, float delay = 0f)
        {
            var line = new BannerLine { From = Time.unscaledTime + delay, Ticket = ++_bannerTickets, Title = title, Subtitle = subtitle, Color = color, Hold = hold, Wanted = wanted, Shown = shown };
            _bannerLines.Enqueue(line);
            if (_bannerUp == null) NextBanner();
            return line.Ticket;
        }

        /// <summary>True once the banner with this ticket has faded, or was dropped before its turn.</summary>
        public bool BannerGone(int ticket) => ticket <= _bannersGone;

        /// <summary>A banner is on screen or about to be.</summary>
        public bool BannerShowing => _bannerUp != null || _bannerLines.Count > 0;

        /// <summary>Banners still waiting for their turn (tests read it).</summary>
        public int BannersWaiting => _bannerLines.Count;

        /// <summary>Drops the banners that have not had their turn; the one that is up fades by itself.</summary>
        public void ForgetBanners()
        {
            _bannerLines.Clear();
            if (_bannerUp == null) _bannersGone = _bannerTickets;
        }

        private void NextBanner()
        {
            while (_bannerLines.Count > 0)
            {
                if (Time.unscaledTime < _bannerLines.Peek().From) return; // Update asks again.
                var line = _bannerLines.Dequeue();
                if (line.Wanted == null || line.Wanted())
                {
                    ShowBanner(line);
                    line.Shown?.Invoke();
                    return;
                }

                _bannersGone = line.Ticket;
            }
        }

        /// <summary>The layer went away with a banner up: its routine died with it, so the queue starts clean.</summary>
        private void OnDisable()
        {
            if (_bannerUp != null) Destroy(_bannerUp.gameObject);
            _bannerUp = null;
            _bannerLines.Clear();
            _bannersGone = _bannerTickets;
        }

        private void ShowBanner(BannerLine line)
        {
            string title = line.Title;
            string subtitle = line.Subtitle;
            var color = line.Color;
            LastBanner = title;
            var group = UiKit.Rect(_root, "Banner", new Vector2(0.5f, BannerHeight), Vector2.zero, new Vector2(1080, 320));
            var strip = UiKit.Image(UiKit.Rect(group, "Strip", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1500, 420)), UiArt.Glow, new Color(0.03f, 0.02f, 0.06f, 0.88f));
            strip.preserveAspect = false;
            // A long title shrinks before it comes near the screen's edges.
            float room = _root.rect.width > 0f ? Mathf.Min(960f, _root.rect.width - 130f) : 950f;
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
            _bannerUp = group;
            StartCoroutine(BannerRoutine(group, strip, head, sub, line));
        }

        private IEnumerator BannerRoutine(RectTransform group, Image strip, TextMeshProUGUI head, TextMeshProUGUI sub, BannerLine line)
        {
            yield return Tween.Run(BannerGrow, t => group.localScale = new Vector3(1, Mathf.LerpUnclamped(0f, 1f, t), 1), Tween.EaseOutBack);
            float hold = line.Hold;
            float read = Mathf.Min(hold, Mathf.Max(BannerReadSeconds, hold * BannerReadShare));
            for (float up = 0f; up < (_bannerLines.Count > 0 ? read : hold); up += Time.unscaledDeltaTime) yield return null;
            yield return Tween.Run(BannerFade, t =>
            {
                float a = 1 - t;
                head.alpha = a;
                sub.alpha = a;
                strip.color = strip.color.WithAlpha(0.88f * a);
            });
            group.gameObject.SetActive(false); // Destroy waits for the end of the frame, the next banner starts in this one.
            Destroy(group.gameObject);
            _bannerUp = null;
            // Nothing left to wait for means every ticket given out is done, the forgotten ones too.
            _bannersGone = _bannerLines.Count > 0 ? line.Ticket : _bannerTickets;
            NextBanner();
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
