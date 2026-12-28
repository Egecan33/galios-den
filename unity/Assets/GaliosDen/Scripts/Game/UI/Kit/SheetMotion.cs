using UnityEngine;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// How every sheet comes and goes. It rises the last stretch from below with
    /// a little mass (it overshoots by a few units and settles) and it drops back
    /// the way it came; both are over well inside a quarter of a second, so
    /// nobody waits for them. A sheet on its way out is closed already: it takes
    /// no taps and <see cref="Up"/> says no, only its picture is still leaving.
    /// With Reduced motion it fades and stays where it is.
    ///
    /// The component sits on the sheet's root and moves its body, and puts the
    /// body back exactly where it was whenever it stops, so opening a sheet
    /// again halfway out never leaves it off its place.
    /// </summary>
    public sealed class SheetMotion : MonoBehaviour
    {
        public const float ArriveSeconds = 0.21f;
        public const float LeaveSeconds = 0.15f;

        private const float Rise = 110f;
        private const float Drop = 90f;

        private enum Way
        {
            Still,
            Arriving,
            Leaving,
        }

        private CanvasGroup _group;
        private RectTransform _body;
        private Vector2 _home;
        private float _scale = 1f;
        private Way _way;
        private float _time;
        private float _from;

        /// <summary>True from the moment a sheet is opened to the moment it is told to close.</summary>
        public static bool Up(Component root)
        {
            if (root == null || !root.gameObject.activeSelf) return false;
            return !root.TryGetComponent<SheetMotion>(out var motion) || motion._way != Way.Leaving;
        }

        /// <summary>Switches the sheet on and brings it in. <paramref name="body"/> is what moves: the card, or the whole page.</summary>
        public static void Arrive(RectTransform root, CanvasGroup group, RectTransform body)
        {
            var motion = Of(root, group, body);
            bool again = motion._way == Way.Leaving;
            root.gameObject.SetActive(true);
            motion._from = again ? group.alpha : 0f;
            group.blocksRaycasts = true;
            Motion.Kill(group);
            motion.Begin(Way.Arriving);
        }

        /// <summary>Sends the sheet out and switches it off at the end.</summary>
        public static void Leave(RectTransform root, CanvasGroup group, RectTransform body)
        {
            if (!Up(root)) return;
            var motion = Of(root, group, body);
            if (!root.gameObject.activeInHierarchy)
            {
                root.gameObject.SetActive(false);
                return;
            }

            motion._from = group.alpha;
            group.blocksRaycasts = false;
            Motion.Kill(group);
            motion.Begin(Way.Leaving);
        }

        /// <summary>Puts an arriving sheet on its place at once, before something else moves its body.</summary>
        public static void Settle(Component root)
        {
            if (root == null || !root.TryGetComponent<SheetMotion>(out var motion) || motion._way != Way.Arriving) return;
            motion.Rest();
            if (motion._group != null) motion._group.alpha = 1f;
        }

        private static SheetMotion Of(RectTransform root, CanvasGroup group, RectTransform body)
        {
            if (!root.TryGetComponent<SheetMotion>(out var motion)) motion = root.gameObject.AddComponent<SheetMotion>();
            motion.Rest();
            motion._group = group;
            motion._body = body;
            if (body != null)
            {
                Motion.Kill(body);
                motion._home = body.anchoredPosition;
                motion._scale = body.localScale.x;
            }

            return motion;
        }

        private void Begin(Way way)
        {
            _way = way;
            _time = 0f;
            Pose(0f);
        }

        private void Update()
        {
            if (_way == Way.Still) return;
            _time += Mathf.Min(Time.unscaledDeltaTime, 0.05f); // a slow frame (the sheet's own first one) does not eat the move
            float t = Mathf.Clamp01(_time / (_way == Way.Arriving ? ArriveSeconds : LeaveSeconds));
            Pose(t);
            if (t < 1f) return;
            bool gone = _way == Way.Leaving;
            Rest();
            if (gone) gameObject.SetActive(false);
        }

        private void Pose(float t)
        {
            bool arriving = _way == Way.Arriving;
            if (_group != null) _group.alpha = arriving ? Mathf.Lerp(_from, 1f, Mathf.Clamp01(t * 1.7f)) : _from * (1f - t * t);
            if (_body == null) return;
            if (Motion.Reduced)
            {
                _body.anchoredPosition = _home;
                return;
            }

            float off = arriving ? 1f - Eases.Apply(Ease.OutBackSoft, t) : t * t;
            _body.anchoredPosition = _home - new Vector2(0f, off * (arriving ? Rise : Drop));
            float s = _scale * (1f - off * (arriving ? 0.035f : 0.03f));
            _body.localScale = new Vector3(s, s, 1f);
        }

        /// <summary>Puts the body back on its place and stops.</summary>
        private void Rest()
        {
            if (_way == Way.Still) return;
            _way = Way.Still;
            if (_body == null) return;
            _body.anchoredPosition = _home;
            _body.localScale = new Vector3(_scale, _scale, 1f);
        }

        private void OnDisable()
        {
            Rest();
            if (_group == null) return;
            _group.alpha = 1f;
            _group.blocksRaycasts = true;
        }
    }
}
