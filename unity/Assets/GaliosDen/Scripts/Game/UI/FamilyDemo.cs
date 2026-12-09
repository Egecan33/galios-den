using GaliosDen.Core.Meta;
using GaliosDen.Game.Art;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// A small looping picture for each living-family lesson, drawn on the
    /// lesson card and beside its Codex entry: a couple and their children
    /// with one lit to go down, a spouse beside a locked door, a might bar
    /// filling season by season, three suitors around the rings, a quill
    /// writing the chronicle. Kit sprites only, on unscaled time.
    /// </summary>
    public sealed class FamilyDemo : MonoBehaviour
    {
        /// <summary>Which picture a lesson's <see cref="Lesson.Picture"/> key asks for.</summary>
        public enum Kind
        {
            Tree,
            MarriedIn,
            Might,
            Match,
            Chronicle,

            /// <summary>Not a family lesson: the heir kept on the stairs while the game is closed (<see cref="LessonCatalog.ResumePicture"/>).</summary>
            Resume,

            /// <summary>The tree's views: a folded branch, then the branch opening into its people.</summary>
            Views,

            /// <summary>True blood or new blood: a gold cousin's child runs true, an outsider's child brings something new.</summary>
            HouseMatch,

            /// <summary>A teacher passes the lesson along the link to a younger pupil, who grows and earns the book.</summary>
            Training,

            /// <summary>A parent falls (the skull), and the child left behind takes on the mark.</summary>
            Marks,
        }

        private const float Unit = 110f;

        private Kind _kind;
        private RectTransform _rt;
        private float _phase;
        private readonly Image[] _people = new Image[5];
        private readonly Image[] _links = new Image[4];
        private readonly Image[] _bits = new Image[4];
        private Image _halo;
        private Image _icon;
        private Image _icon2;
        private Image _bar;
        private Image _barFill;

        public Kind Showing => _kind;

        /// <summary>The picture for a lesson's picture key, or null when the key names none.</summary>
        public static Kind? For(string picture)
        {
            switch (picture)
            {
                case LessonCatalog.FamilyTreePicture: return Kind.Tree;
                case LessonCatalog.MarriedInPicture: return Kind.MarriedIn;
                case LessonCatalog.MightPicture: return Kind.Might;
                case LessonCatalog.MatchPicture: return Kind.Match;
                case LessonCatalog.ChroniclePicture: return Kind.Chronicle;
                case LessonCatalog.ResumePicture: return Kind.Resume;
                case LessonCatalog.TreeViewsPicture: return Kind.Views;
                case LessonCatalog.HouseMatchPicture: return Kind.HouseMatch;
                case LessonCatalog.TrainingPicture: return Kind.Training;
                case LessonCatalog.MarksPicture: return Kind.Marks;
                default: return null;
            }
        }

        /// <summary>Draws the picture <paramref name="size"/> units across; null when the lesson has none.</summary>
        public static FamilyDemo Create(UiContext ui, RectTransform parent, Vector2 anchor, Vector2 position, float size, Lesson lesson)
        {
            var kind = lesson != null ? For(lesson.Picture) : null;
            if (!kind.HasValue) return null;
            var rt = UiKit.Rect(parent, "FamilyPicture", anchor, position, new Vector2(Unit, Unit));
            rt.localScale = Vector3.one * (size / Unit);
            var demo = rt.gameObject.AddComponent<FamilyDemo>();
            demo._rt = rt;
            demo._kind = kind.Value;
            demo._phase = Random.value * 2f;
            demo.Build(ui);
            demo.Draw(0f);
            return demo;
        }

        private void Build(UiContext ui)
        {
            var plate = ui.Chrome.Sprite(_rt, "Plate", UiArt.Disc, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Unit, Unit), new Color(0.08f, 0.06f, 0.11f, 0.9f));
            plate.raycastTarget = false;
            for (int i = 0; i < _links.Length; i++) _links[i] = Piece(ui, UiArt.Pill, new Vector2(4, 4), UiColors.GoldDeep);
            _halo = Piece(ui, UiArt.RingThick, new Vector2(30, 30), UiColors.Gold);
            for (int i = 0; i < _people.Length; i++) _people[i] = Piece(ui, UiArt.Disc, new Vector2(20, 20), UiColors.Ivory);
            for (int i = 0; i < _bits.Length; i++) _bits[i] = Piece(ui, UiArt.Pill, new Vector2(40, 6), UiColors.Parchment);
            _bar = Piece(ui, UiArt.Pill, new Vector2(16, 70), new Color(1f, 1f, 1f, 0.12f));
            _barFill = Piece(ui, UiArt.Pill, new Vector2(16, 70), UiColors.Gold);
            _barFill.rectTransform.pivot = new Vector2(0.5f, 0f);
            _icon = Piece(ui, UiArt.Icon(IconId.Lock), new Vector2(26, 26), UiColors.Parchment);
            _icon2 = Piece(ui, UiArt.Icon(IconId.Coin), new Vector2(18, 18), UiColors.Gold);
        }

        private Image Piece(UiContext ui, Sprite sprite, Vector2 size, Color color)
        {
            var image = ui.Chrome.Sprite(_rt, "Piece", sprite, new Vector2(0.5f, 0.5f), Vector2.zero, size, color);
            image.raycastTarget = false;
            image.preserveAspect = false;
            return image;
        }

        private void Update() => Draw(Time.unscaledTime + _phase);

        private void Draw(float time)
        {
            Hide();
            switch (_kind)
            {
                case Kind.Tree: Tree(time % 3.2f / 3.2f); break;
                case Kind.MarriedIn: MarriedIn(time); break;
                case Kind.Might: Might(time % 3.0f / 3.0f); break;
                case Kind.Match: Match(time); break;
                case Kind.Resume: Resume(time % 3.6f / 3.6f); break;
                case Kind.Views: Views(time % 3.4f / 3.4f); break;
                case Kind.HouseMatch: HouseMatch(time % 4f / 4f); break;
                case Kind.Training: Training(time % 3.6f / 3.6f); break;
                case Kind.Marks: Marks(time % 3.6f / 3.6f); break;
                default: Chronicle(time % 2.8f / 2.8f); break;
            }
        }

        private void Hide()
        {
            foreach (var p in _people) Set(p, Vector2.zero, 0f, UiColors.Ivory, 0f);
            foreach (var l in _links) l.color = Color.clear;
            foreach (var b in _bits) b.color = Color.clear;
            _halo.color = Color.clear;
            _icon.color = Color.clear;
            _icon2.color = Color.clear;
            _bar.color = Color.clear;
            _barFill.color = Color.clear;
        }

        private static void Set(Image image, Vector2 position, float size, Color color, float alpha)
        {
            image.rectTransform.anchoredPosition = position;
            image.rectTransform.sizeDelta = new Vector2(size, size);
            image.color = color.WithAlpha(alpha);
        }

        private static void Line(Image line, Vector2 from, Vector2 to, Color color)
        {
            var rt = line.rectTransform;
            rt.anchoredPosition = (from + to) * 0.5f;
            float length = (to - from).magnitude;
            rt.sizeDelta = new Vector2(length + 4f, 4f);
            rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(to.y - from.y, to.x - from.x) * Mathf.Rad2Deg);
            line.color = color;
        }

        private static float Pop(float t, float at) => Mathf.Clamp01((t - at) / 0.12f);

        /// <summary>Two parents, then three children pop in one by one; a gold ring finds the one who goes down.</summary>
        private void Tree(float t)
        {
            var a = new Vector2(-14, 22);
            var b = new Vector2(14, 22);
            Line(_links[0], a, b, UiColors.GoldDeep);
            Line(_links[1], new Vector2(0, 22), new Vector2(0, 2), UiColors.GoldDeep);
            Line(_links[2], new Vector2(-26, 2), new Vector2(26, 2), UiColors.GoldDeep);
            Set(_people[0], a, 20f, UiColors.Ivory, 1f);
            Set(_people[1], b, 20f, UiColors.Parchment, 0.7f);
            for (int i = 0; i < 3; i++)
            {
                float pop = Pop(t, 0.12f + i * 0.14f);
                Set(_people[2 + i], new Vector2(-26 + i * 26, -18), 16f * pop, UiColors.Ivory, pop);
            }

            if (t > 0.62f)
            {
                float glow = Mathf.Clamp01((t - 0.62f) / 0.15f);
                _halo.rectTransform.anchoredPosition = new Vector2(26, -18);
                _halo.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(40f, 26f, glow);
                _halo.color = UiColors.Gold.WithAlpha(glow);
                _people[4].color = UiColors.Gold;
            }
        }

        /// <summary>The heir and a spouse, linked; only the heir may pass the door, the spouse's lock pulses.</summary>
        private void MarriedIn(float time)
        {
            var heir = new Vector2(-18, 12);
            var spouse = new Vector2(18, 12);
            Line(_links[0], heir, spouse, UiColors.GoldDeep);
            Set(_people[0], heir, 24f, UiColors.Gold, 1f);
            Set(_people[1], spouse, 24f, UiColors.Parchment, 0.65f);
            float pulse = 1f + 0.12f * Mathf.Sin(time * 5f);
            _icon.rectTransform.anchoredPosition = new Vector2(18, -22);
            _icon.rectTransform.localScale = Vector3.one * pulse;
            _icon.color = UiColors.Burden;
            float drop = (time % 1.6f) / 1.6f;
            _halo.rectTransform.anchoredPosition = heir + new Vector2(0, -34f * drop);
            _halo.rectTransform.sizeDelta = Vector2.one * 14f;
            _halo.color = UiColors.Gold.WithAlpha(1f - drop);
        }

        /// <summary>A bar fills in four steps, one per season; a dot pops at each step.</summary>
        private void Might(float t)
        {
            _bar.rectTransform.anchoredPosition = new Vector2(16, 0);
            _bar.color = new Color(1f, 1f, 1f, 0.12f);
            int steps = Mathf.Min(4, Mathf.FloorToInt(t / 0.18f));
            float fill = steps / 4f;
            _barFill.rectTransform.anchoredPosition = new Vector2(16, -35);
            _barFill.rectTransform.sizeDelta = new Vector2(16, Mathf.Max(4f, 70f * fill));
            _barFill.color = UiColors.Gold;
            Set(_people[0], new Vector2(-18, 0), 26f, UiColors.Ivory, 1f);
            for (int i = 0; i < 4; i++)
            {
                float pop = Pop(t, i * 0.18f + 0.18f);
                Set(_people[1 + i], new Vector2(36, -26 + i * 17), 8f * pop, UiColors.Gold, pop);
            }
        }

        /// <summary>Three suitors around the rings, lit in turn; a coin bounces for the dowry.</summary>
        private void Match(float time)
        {
            _icon.sprite = UiArt.Icon(IconId.Rings);
            _icon.rectTransform.anchoredPosition = new Vector2(0, -6);
            _icon.rectTransform.localScale = Vector3.one * 1.3f;
            _icon.color = UiColors.Gold;
            int lit = Mathf.FloorToInt(time / 0.7f) % 3;
            for (int i = 0; i < 3; i++)
            {
                var p = new Vector2(-30 + i * 30, 28);
                Set(_people[i], p, i == lit ? 20f : 16f, i == lit ? UiColors.Ivory : UiColors.Parchment, i == lit ? 1f : 0.55f);
            }

            float bounce = Mathf.Abs(Mathf.Sin(time * 4f));
            _icon2.rectTransform.anchoredPosition = new Vector2(30, -32 + bounce * 8f);
            _icon2.color = UiColors.Gold;
        }

        /// <summary>
        /// Two couples side by side. Left, wed to a gold cousin: the child glows gold (the blood runs true).
        /// Right, wed to an outsider: the child gets a new star. Each side lights in turn.
        /// </summary>
        private void HouseMatch(float t)
        {
            bool left = t < 0.5f;
            float phase = Mathf.Clamp01((t % 0.5f) / 0.25f);
            for (int side = 0; side < 2; side++)
            {
                float x = side == 0 ? -24f : 24f;
                bool lit = (side == 0) == left;
                float alpha = lit ? 1f : 0.45f;
                var a = new Vector2(x - 11, 24);
                var b = new Vector2(x + 11, 24);
                var spouseInk = side == 0 ? UiColors.Gold : UiColors.Parchment;
                Line(_links[side * 2], a, b, (side == 0 ? UiColors.Gold : UiColors.GoldDeep).WithAlpha(alpha));
                Line(_links[side * 2 + 1], new Vector2(x, 24), new Vector2(x, -4), UiColors.GoldDeep.WithAlpha(alpha));
                Set(_people[side * 2], a, 16f, UiColors.Ivory, alpha);
                Set(_people[side * 2 + 1], b, 16f, spouseInk, alpha);
            }

            var child = new Vector2(left ? -24f : 24f, -16);
            Set(_people[4], child, 18f * Mathf.Max(0.4f, phase), left ? UiColors.Gold : UiColors.Ivory, 1f);
            if (left)
            {
                _halo.rectTransform.anchoredPosition = child;
                _halo.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(36f, 26f, phase);
                _halo.color = UiColors.Gold.WithAlpha(phase);
            }
            else
            {
                _icon2.sprite = UiArt.Icon(IconId.Star);
                _icon2.rectTransform.anchoredPosition = child + new Vector2(14, -14);
                _icon2.color = UiColors.Ivory.WithAlpha(phase);
            }
        }

        /// <summary>A teacher and a younger pupil; a spark runs along the link twice, the pupil grows, then the book.</summary>
        private void Training(float t)
        {
            var teacher = new Vector2(-26, 16);
            var pupil = new Vector2(26, -10);
            Line(_links[0], teacher, pupil, UiColors.GoldDeep);
            Set(_people[0], teacher, 24f, UiColors.Ivory, 1f);
            int step = t < 0.4f ? 0 : t < 0.8f ? 1 : 2;
            Set(_people[1], pupil, 14f + step * 3f, step == 2 ? UiColors.Gold : UiColors.Ivory, 1f);
            if (step < 2)
            {
                float run = (t % 0.4f) / 0.4f;
                var spark = Vector2.Lerp(teacher, pupil, run);
                _bits[0].rectTransform.anchoredPosition = spark;
                _bits[0].rectTransform.sizeDelta = new Vector2(8, 8);
                _bits[0].rectTransform.localRotation = Quaternion.identity;
                _bits[0].color = UiColors.Gold;
            }
            else
            {
                float pop = Pop(t, 0.8f);
                _icon.sprite = UiArt.Icon(IconId.Book);
                _icon.rectTransform.anchoredPosition = pupil + new Vector2(0, 26);
                _icon.rectTransform.localScale = Vector3.one * pop;
                _icon.color = UiColors.Gold;
            }
        }

        /// <summary>A parent above a child; the parent falls (dims, a skull), then the child's ring turns red and gold.</summary>
        private void Marks(float t)
        {
            var parent = new Vector2(0, 24);
            var child = new Vector2(0, -16);
            bool fallen = t > 0.3f;
            Line(_links[0], parent, child, UiColors.GoldDeep.WithAlpha(fallen ? 0.4f : 1f));
            Set(_people[0], parent, 20f, fallen ? UiColors.Parchment : UiColors.Ivory, fallen ? 0.35f : 1f);
            Set(_people[1], child, 18f, UiColors.Ivory, 1f);
            if (fallen)
            {
                float pop = Pop(t, 0.3f);
                _icon.sprite = UiArt.Icon(IconId.Skull);
                _icon.rectTransform.anchoredPosition = parent + new Vector2(22, 4);
                _icon.rectTransform.localScale = Vector3.one * 0.8f * pop;
                _icon.color = UiColors.Danger;
            }

            if (t > 0.6f)
            {
                float glow = Mathf.Clamp01((t - 0.6f) / 0.15f);
                _halo.rectTransform.anchoredPosition = child;
                _halo.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(40f, 28f, glow);
                _halo.color = UiColors.Danger.WithAlpha(glow);
                _icon2.sprite = UiArt.Icon(IconId.Fang);
                _icon2.rectTransform.anchoredPosition = child + new Vector2(20, -12);
                _icon2.color = UiColors.Gold.WithAlpha(glow);
            }
        }

        /// <summary>
        /// A couple and one child; beside the child a folded branch (a ring
        /// with a plus) pulses, then opens: two more children spread out of it.
        /// </summary>
        private void Views(float t)
        {
            var a = new Vector2(-14, 26);
            var b = new Vector2(14, 26);
            Line(_links[0], a, b, UiColors.GoldDeep);
            Line(_links[1], new Vector2(0, 26), new Vector2(0, 8), UiColors.GoldDeep);
            Line(_links[2], new Vector2(-28, 8), new Vector2(28, 8), UiColors.GoldDeep);
            Set(_people[0], a, 20f, UiColors.Ivory, 1f);
            Set(_people[1], b, 16f, UiColors.Parchment, 0.6f);
            Set(_people[2], new Vector2(-28, -10), 16f, UiColors.Ivory, 1f);
            var stub = new Vector2(28, -10);
            float open = Mathf.Clamp01((t - 0.5f) / 0.18f);
            float pulse = 1f + 0.1f * Mathf.Sin(t * 30f);
            Set(_halo, stub, 22f * pulse, UiColors.Parchment, 1f - open);
            _icon.sprite = UiArt.Icon(IconId.Plus);
            _icon.rectTransform.anchoredPosition = stub;
            _icon.rectTransform.localScale = Vector3.one * 0.55f;
            _icon.color = UiColors.Parchment.WithAlpha(1f - open);
            if (open <= 0f) return;
            Set(_people[3], Vector2.Lerp(stub, new Vector2(6, -32), open), 14f * open, UiColors.Parchment, open);
            Set(_people[4], Vector2.Lerp(stub, new Vector2(36, -32), open), 14f * open, UiColors.Parchment, open);
            Line(_links[3], new Vector2(28, 8), Vector2.Lerp(stub, new Vector2(20, -20), open), UiColors.GoldDeep.WithAlpha(open));
        }

        /// <summary>A quill writes three lines, one after the other.</summary>
        /// <summary>
        /// The heir walks down the stairs and stops; the dark falls over
        /// everything (the game closed) and lifts; the heir is still on the
        /// same step, ringed in gold, the descent icon lit beside them.
        /// </summary>
        private void Resume(float t)
        {
            for (int i = 0; i < 4; i++)
            {
                var step = _bits[i].rectTransform;
                step.pivot = new Vector2(0.5f, 0.5f);
                step.localRotation = Quaternion.identity;
                step.anchoredPosition = new Vector2(-30 + i * 20, 14 - i * 16);
                step.sizeDelta = new Vector2(24f, 6f);
                _bits[i].color = UiColors.Parchment.WithAlpha(0.8f);
            }

            float walk = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.38f)) * 2f;
            var heir = new Vector2(-30 + walk * 20, 14 - walk * 16 + 13);
            Set(_people[0], heir, 18f, UiColors.Ivory, 1f);

            // The dark: up from nothing over the picture and away again, the heir untouched beneath it.
            float shut = t < 0.45f ? 0f : t < 0.55f ? (t - 0.45f) / 0.1f : t < 0.66f ? 1f : t < 0.76f ? 1f - (t - 0.66f) / 0.1f : 0f;
            var dark = _bar.rectTransform;
            dark.localRotation = Quaternion.identity;
            dark.anchoredPosition = Vector2.zero;
            dark.sizeDelta = new Vector2(104f, 104f * shut);
            _bar.color = new Color(0.02f, 0.01f, 0.03f, 0.92f * (shut > 0f ? 1f : 0f));
            _bar.transform.SetAsLastSibling();

            float kept = Pop(t, 0.78f);
            if (kept > 0f)
            {
                Set(_halo, heir, 30f + 6f * Mathf.Sin(t * 30f) * (1f - kept), UiColors.Gold, kept);
                _icon.sprite = UiArt.Icon(IconId.Descend);
                _icon.rectTransform.localScale = Vector3.one;
                _icon.rectTransform.anchoredPosition = new Vector2(30, 30);
                _icon.color = UiColors.Gold.WithAlpha(kept);
            }
        }

        private void Chronicle(float t)
        {
            _icon.sprite = UiArt.Icon(IconId.Quill);
            _icon.rectTransform.localScale = Vector3.one;
            for (int i = 0; i < 3; i++)
            {
                float write = Mathf.Clamp01((t - i * 0.25f) / 0.22f);
                var line = _bits[i].rectTransform;
                line.pivot = new Vector2(0f, 0.5f);
                line.anchoredPosition = new Vector2(-30, 22 - i * 20);
                line.sizeDelta = new Vector2(Mathf.Max(0.01f, 56f * write), 6f);
                _bits[i].color = UiColors.Parchment.WithAlpha(write > 0f ? 0.85f : 0f);
                if (write > 0f && write < 1f) _icon.rectTransform.anchoredPosition = new Vector2(-30 + 56f * write + 8f, 30 - i * 20);
            }

            if (t >= 0.72f) _icon.rectTransform.anchoredPosition = new Vector2(30, -36);
            _icon.color = UiColors.Gold;
        }
    }
}
