using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The interface as a Colorblind heir sees it. The den is greyed by the
    /// camera pass, but the canvas is drawn after the camera, so the HUD and
    /// the Hall get this instead: one thin grey film over everything on the
    /// canvas, which takes some colour out of the gold, the health and the
    /// gene chips without touching a single label. It is kept light on
    /// purpose: at full strength ivory text on a panel still reads at about
    /// 5:1. Hidden (and free) for every other heir.
    /// </summary>
    public sealed class SenseFilm : MonoBehaviour
    {
        /// <summary>The film's grey.</summary>
        public static readonly Color Tint = new Color(0.28f, 0.28f, 0.3f);

        /// <summary>The film's opacity for a Colorblind heir. Zero switches the film off for good.</summary>
        public const float FullAlpha = 0.24f;

        private Image _image;
        private Transform _under;
        private float _strength;

        /// <summary>
        /// The film for the canvas at <paramref name="canvasRoot"/>. It stays below
        /// <paramref name="under"/> (the fader) while no screen is open above that.
        /// </summary>
        public static SenseFilm Create(Transform canvasRoot, Transform under = null)
        {
            var rt = UiKit.Stretch(canvasRoot, "SenseFilm");
            var film = rt.gameObject.AddComponent<SenseFilm>();
            film._under = under;
            film._image = rt.gameObject.AddComponent<Image>();
            film._image.raycastTarget = false;
            film._image.color = new Color(Tint.r, Tint.g, Tint.b, 0f);
            rt.gameObject.SetActive(false);
            return film;
        }

        /// <summary>True while the film is drawn.</summary>
        public bool Showing => gameObject.activeSelf;

        /// <summary>0 to 1: how much of the film is laid over the canvas. It follows the heir's Colorblind sense as it eases.</summary>
        public float Strength
        {
            get => _strength;
            set
            {
                value = Mathf.Clamp01(value);
                bool on = value * FullAlpha > 0.001f;
                if (on != gameObject.activeSelf) gameObject.SetActive(on);
                if (on) Place();
                if (value == _strength) return;
                _strength = value;
                _image.color = new Color(Tint.r, Tint.g, Tint.b, FullAlpha * value);
            }
        }

        /// <summary>
        /// Keeps the film right over the topmost open screen. Screens put
        /// themselves last when they open (the picker, the summary), so the
        /// film follows them up; with none of them open that leaves it under
        /// the fader, and a fade still ends in black.
        /// </summary>
        private void Place()
        {
            var parent = transform.parent;
            if (parent == null) return;
            int mine = transform.GetSiblingIndex();
            int top = -1;
            for (int i = parent.childCount - 1; i >= 0 && top < 0; i--)
            {
                if (i == mine) continue;
                var child = parent.GetChild(i);
                if (child == _under || !child.gameObject.activeSelf) continue;
                top = i;
            }

            if (top < 0) return;
            int want = mine < top ? top : top + 1;
            if (want != mine) transform.SetSiblingIndex(want);
        }
    }
}
