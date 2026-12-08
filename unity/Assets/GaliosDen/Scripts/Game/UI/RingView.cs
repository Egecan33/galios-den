using GaliosDen.Core.Rules;
using GaliosDen.Game.Art;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The timing cue. A coloured ring closes onto a white target ring; the
    /// target lights up inside the Perfect window. Heavy slams get a second
    /// ring and "!!", the Monk gets "PERFECT ONLY": shape and words, not just colour.
    /// </summary>
    public sealed class RingView : MonoBehaviour
    {
        private const float TargetSize = 230f;
        private RectTransform _root;
        private Image _backing;
        private Image _target;
        private Image _approach;
        private Image _outer;
        private TextMeshProUGUI _tag;
        private float _scale = 1f;
        private Color _color;
        private float _fade;
        private bool _hidden;

        public static RingView Create(UiKit ui, Transform parent)
        {
            var root = UiKit.Rect(parent, "TimingRing", new Vector2(0, 0), Vector2.zero, new Vector2(TargetSize, TargetSize));
            var view = root.gameObject.AddComponent<RingView>();
            view._root = root;
            view._backing = UiKit.Image(UiKit.Rect(root, "Backing", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * TargetSize), SpriteFactory.SoftDisc, new Color(0, 0, 0, 0.25f));
            view._target = UiKit.Image(UiKit.Rect(root, "Target", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * TargetSize), SpriteFactory.ThinRing, Color.white);
            view._approach = UiKit.Image(UiKit.Rect(root, "Approach", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * TargetSize), SpriteFactory.Ring, Palette.Perfect);
            view._outer = UiKit.Image(UiKit.Rect(root, "Outer", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * TargetSize * 1.18f), SpriteFactory.ThinRing, Palette.Heavy);
            view._tag = ui.Label(root, "Tag", "", 40, Palette.Ink, new Vector2(0.5f, 0.5f), new Vector2(0, -TargetSize * 0.5f - 50), new Vector2(520, 60));
            root.gameObject.SetActive(false);
            return view;
        }

        /// <param name="hidden">The closing ring fades out halfway: the player keeps the beat.</param>
        public void Show(bool heavy, bool perfectOnly, bool hidden, float scale)
        {
            _scale = scale;
            _hidden = hidden;
            _color = heavy ? Palette.Heavy : perfectOnly ? Palette.MonkOnly : Palette.Perfect;
            _approach.color = _color;
            _outer.gameObject.SetActive(heavy);
            _tag.text = heavy ? "<color=#FF3B3B>!! HEAVY !!</color>"
                : perfectOnly ? "<color=#C59BFF>PERFECT ONLY</color>"
                : hidden ? "<color=#CFC6E6>TRUST THE BEAT</color>" : "";
            _fade = 1f;
            _root.gameObject.SetActive(true);
        }

        /// <param name="anchored">Position in the overlay canvas.</param>
        /// <param name="timeToImpact">Seconds until the swing lands; negative when overdue.</param>
        public void Tick(Vector2 anchored, float progress, float timeToImpact)
        {
            if (!_root.gameObject.activeSelf) return;
            _root.anchoredPosition = anchored;
            _root.localScale = Vector3.one * _scale;

            float closing = Mathf.Lerp(3.0f, 1.0f, Mathf.Clamp01(progress));
            if (timeToImpact < 0) closing = Mathf.Lerp(1f, 0.82f, Mathf.Clamp01((float)(-timeToImpact / Balance.GoodLateWindow)));
            _approach.rectTransform.localScale = Vector3.one * closing;
            _outer.rectTransform.localScale = Vector3.one * (closing + 0.12f);

            bool inPerfect = Mathf.Abs(timeToImpact) <= Balance.PerfectWindow;
            bool inGood = timeToImpact <= Balance.GoodEarlyWindow && timeToImpact >= -Balance.GoodLateWindow;
            _target.color = inPerfect ? Palette.Perfect : inGood ? Color.white : Palette.InkSoft.WithAlpha(0.7f);
            _target.rectTransform.localScale = Vector3.one * (inPerfect ? 1.1f : 1f);
            _backing.color = new Color(0, 0, 0, inGood ? 0.4f : 0.22f);
            float alpha = Mathf.Clamp01(progress * 4f) * _fade;
            if (_hidden)
            {
                float start = (float)Balance.HiddenRingFraction;
                alpha *= Mathf.Clamp01(1f - (progress - start) / 0.1f);
                _outer.color = Palette.Heavy.WithAlpha(alpha);
                // Keep the target honest: no Perfect glow to give the beat away.
                if (progress > start) _target.color = Palette.InkSoft.WithAlpha(0.7f);
            }

            _approach.color = _color.WithAlpha(alpha);
        }

        public void Hide()
        {
            _root.gameObject.SetActive(false);
        }
    }
}
