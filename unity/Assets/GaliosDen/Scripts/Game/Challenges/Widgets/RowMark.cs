using GaliosDen.Core.Combat;
using GaliosDen.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.Challenges
{
    /// <summary>
    /// The count of Perfects in a row: a small diamond with the number in it,
    /// beside the judgement word that raised it, from the third on
    /// (<see cref="PerfectRow"/>). It is gold, then amber, then a glowing
    /// ember. When the row ends the last number stands beside the word that
    /// ended it, goes grey, cracks down the middle and falls. It rides with its
    /// word (<see cref="JudgementPopups"/>) and never outlives it.
    /// </summary>
    internal sealed class RowMark
    {
        /// <summary>Room the diamond needs beside a word, in stage units.</summary>
        public const float Width = 134f;

        private const float Size = 92f;
        private const float Rim = 8f;

        /// <summary>How long a broken count is still whole, and how long it falls.</summary>
        private const float CrackAt = 0.2f;
        private const float FallSeconds = 0.5f;

        private static readonly Color Ash = new Color(0.52f, 0.5f, 0.55f);
        private static readonly Color Dark = new Color(0.09f, 0.045f, 0.12f);

        private readonly RectTransform _root;
        private readonly CanvasGroup _group;
        private readonly Image _glow;
        private readonly RectTransform[] _halves = new RectTransform[2];
        private readonly Image[] _rims = new Image[2];
        private readonly Image[] _faces = new Image[2];
        private readonly TextMeshProUGUI _count;
        private ChallengeTheme _theme;
        private float _age = -1f;
        private int _step;
        private bool _stepped;
        private bool _broken;
        private bool _reduced;

        public RowMark(UiKit ui, RectTransform parent)
        {
            _root = Draw.Group(parent, "row");
            _group = _root.gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _glow = Draw.Image(_root, "Glow", ChallengeSprites.SoftDot, Color.clear, Vector2.zero, new Vector2(Size * 2f, Size * 2f));
            for (int i = 0; i < 2; i++)
            {
                _halves[i] = Draw.Group(_root, "half");
                _rims[i] = Half(_halves[i], "Rim", Size + Rim * 2f, i);
                _faces[i] = Half(_halves[i], "Face", Size, i);
            }

            _count = Draw.Display(ui, _root, "Count", "", 48f, new Vector2(0f, 1f), new Vector2(Size, Size));
            _root.gameObject.SetActive(false);
        }

        /// <summary>The number on the mark while it shows, else 0.</summary>
        public int Count { get; private set; }

        /// <summary>The mark that shows is one that has just broken.</summary>
        public bool Broken => _age >= 0f && _broken;

        private static Image Half(RectTransform parent, string name, float size, int side)
        {
            var image = Draw.Image(parent, name, ChallengeSprites.Diamond, Color.white, Vector2.zero, new Vector2(size, size));
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Horizontal;
            image.fillOrigin = side == 0 ? (int)Image.OriginHorizontal.Left : (int)Image.OriginHorizontal.Right;
            image.fillAmount = 0.5f;
            return image;
        }

        public void Show(int count, bool broken, ChallengeTheme theme, bool reducedMotion)
        {
            _theme = theme;
            _reduced = reducedMotion;
            _broken = broken;
            _age = 0f;
            Count = count;
            _step = PerfectRow.StepOf(count);
            _stepped = !broken && PerfectRow.StepOf(count - 1) < _step;
            _count.SetText("{0}", count);
            Draw.Plain(_count, Dark);
            _root.gameObject.SetActive(true);
            _root.SetAsLastSibling();
            Paint(0f);
        }

        public void Hide()
        {
            if (_age < 0f) return;
            _age = -1f;
            Count = 0;
            _root.gameObject.SetActive(false);
        }

        /// <summary>Rides beside its word: <paramref name="at"/>, <paramref name="scale"/> and <paramref name="alpha"/> are the word's own.</summary>
        public void Tick(float dt, Vector2 at, float scale, float alpha)
        {
            if (_age < 0f) return;
            _age += dt;
            if (alpha <= 0f || (_broken && _age >= CrackAt + FallSeconds))
            {
                Hide();
                return;
            }

            // A new step swells once as it is reached; between steps the diamond only pops with its word.
            float swell = _stepped && !_reduced ? 0.35f * Mathf.Sin(Mathf.Clamp01((_age - 0.08f) / 0.26f) * Mathf.PI) : 0f;
            float size = scale * (0.92f + 0.08f * _step + swell);
            _root.anchoredPosition = at;
            _root.localScale = new Vector3(size, size, 1f);
            _group.alpha = alpha;
            Paint(_broken ? Mathf.Clamp01((_age - CrackAt) / FallSeconds) : 0f);
        }

        /// <param name="fall">0 while the diamond is whole, 1 once its halves are gone.</param>
        private void Paint(float fall)
        {
            var warm = _step >= 3 ? _theme.Ember : _step == 2 ? _theme.GoldDeep : _theme.Gold;
            float ash = _broken ? Mathf.Clamp01(_age / CrackAt) : 0f;
            var face = Color.Lerp(warm, _theme.Pick(Ash), ash);
            var rim = Color.Lerp(_step >= 3 ? _theme.GoldPale : Dark, Dark, ash);
            float gone = 1f - fall * fall;
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                _rims[i].color = ChallengeTheme.Fade(rim, gone);
                _faces[i].color = ChallengeTheme.Fade(face, gone);
                float part = _broken ? Mathf.Clamp01(_age / CrackAt) * 3f : 0f;
                float x = part + (_reduced ? 8f : 30f) * Draw.EaseOutCubic(fall);
                float y = _reduced ? 0f : -96f * fall * fall + 26f * fall;
                _halves[i].anchoredPosition = new Vector2(side * x, y);
                _halves[i].localEulerAngles = new Vector3(0f, 0f, _reduced ? 0f : -side * 38f * fall);
            }

            _count.alpha = Mathf.Clamp01(1f - fall * 2f);
            float beat = _reduced ? 0.8f : 0.8f + 0.2f * Mathf.Sin(_age * 14f);
            float glow = _broken ? 0f : (_step >= 3 ? 0.62f : _step == 2 ? 0.34f : 0f) * beat;
            _glow.color = ChallengeTheme.Fade(warm, glow);
        }
    }
}
