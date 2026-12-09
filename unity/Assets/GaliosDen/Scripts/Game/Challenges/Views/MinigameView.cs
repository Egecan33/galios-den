using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Minigames;
using GaliosDen.Game.World;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.Challenges.Views
{
    /// <summary>
    /// What the nine event-room views share: the room's turn and input, the
    /// pill high on the screen (rooms have no enemy to ride), the words a
    /// room ends with, and the room itself, lit and resolved when one is on
    /// screen. Every view still draws its tap targets where the rules judge
    /// them, so it plays the same with no room at all (the lab, the tests).
    /// </summary>
    public abstract class MinigameView : ChallengeView
    {
        protected abstract MinigameId Id { get; }

        public override ChallengeTurn Turn => ChallengeTurn.Minigame;

        public override InputKind Input => MinigameCatalog.Info(Id).Input;

        public override Vector2? PillAnchor => new Vector2(0f, 770f);

        public override Vector2 JudgeAnchor => new Vector2(0f, 430f);

        /// <summary>The room on screen, or null in the lab and the tests.</summary>
        protected EventRoomView Room => Context != null && Context.Room != null && Context.Room.Showing ? Context.Room : null;

        /// <summary>Flashes the room's light on <paramref name="anchor"/>, when there is a room.</summary>
        protected void Light(Transform anchor, Color color, float size = 1.2f)
        {
            var room = Room;
            if (room != null && anchor != null) room.Highlight(anchor, color, size);
        }

        /// <summary>A room anchor on the stage, or <paramref name="fallback"/> with no room.</summary>
        protected Vector2 RoomPoint(Transform anchor, Vector2 fallback) => Room != null ? Anchor(anchor, fallback) : fallback;

        /// <summary>The second line under PERFECT / GOOD / FAILED; null for none.</summary>
        protected virtual string Subtitle(ChallengeVerdict verdict) => null;

        public override bool Describe(ChallengeVerdict verdict, int index, out JudgementStyle style, out string main, out string sub)
        {
            ChallengeWords.Default(Turn, verdict, out style, out main, out sub);
            sub = Subtitle(verdict);
            return true;
        }

        protected override void OnJudged(ChallengeVerdict verdict, int index)
        {
            // A room ends in one verdict: the lid opens or bites, the door parts or flares.
            if (index == 0) Room?.Resolve(verdict.Landed);
        }
    }

    /// <summary>A horizontal time bar: a dark track and a fill that runs out from the right.</summary>
    public sealed class TimeBar
    {
        private readonly Image _track;
        private readonly Image _fill;
        private readonly Image _mark;
        private readonly float _width;
        private float _shown = -1f;

        public TimeBar(Transform parent, string name, Vector2 center, float width, float height = 18f)
        {
            _width = width;
            _track = Draw.Sliced(parent, name + "Track", ChallengeTheme.Obsidian, center, new Vector2(width + 8f, height + 8f));
            _fill = Draw.Sliced(parent, name + "Fill", Color.white, center - new Vector2(width * 0.5f, 0f), new Vector2(width, height));
            _fill.rectTransform.pivot = new Vector2(0f, 0.5f);
            _mark = Draw.Image(parent, name + "Mark", ChallengeSprites.Diamond, Color.white, center, new Vector2(26f, 26f));
            _mark.gameObject.SetActive(false);
        }

        public Image Fill => _fill;

        /// <summary>A diamond over the bar at <paramref name="share"/> of its length (the Perfect line).</summary>
        public void Mark(float share, Color color)
        {
            var at = _track.rectTransform.anchoredPosition;
            _mark.rectTransform.anchoredPosition = at + new Vector2((Mathf.Clamp01(share) - 0.5f) * _width, 0f);
            _mark.color = color;
            _mark.gameObject.SetActive(true);
        }

        public void HideMark() => _mark.gameObject.SetActive(false);

        /// <summary>Shows <paramref name="left"/> (0 to 1) of the time in <paramref name="color"/>.</summary>
        public void Set(float left, Color color)
        {
            left = Mathf.Clamp01(left);
            if (Mathf.Abs(left - _shown) > 0.0015f)
            {
                _shown = left;
                float w = _width * left;
                _fill.rectTransform.sizeDelta = new Vector2(Mathf.Max(0f, w), _fill.rectTransform.sizeDelta.y);
                Draw.Show(_fill, w > 2f);
            }

            _fill.color = color;
        }

        public void Show(bool visible)
        {
            Draw.Show(_track, visible);
            Draw.Show(_fill, visible && _shown > 0f);
            if (!visible) Draw.Show(_mark, false);
        }
    }

    /// <summary>A row of pips that fill one by one and pop as they do.</summary>
    public sealed class PipRow
    {
        private readonly Image[] _pips;
        private readonly float[] _pop;
        private int _count;
        private int _filled = -1;

        public PipRow(Transform parent, string name, int capacity, Sprite sprite, float size)
        {
            _pips = new Image[capacity];
            _pop = new float[capacity];
            for (int i = 0; i < capacity; i++)
            {
                _pips[i] = Draw.Image(parent, name + i, sprite, Color.white, Vector2.zero, new Vector2(size, size));
                _pop[i] = -1f;
            }
        }

        public int Count => _count;

        public Image this[int index] => _pips[index];

        /// <summary>Shows <paramref name="count"/> pips centred on <paramref name="center"/>.</summary>
        public void Layout(int count, Vector2 center, float spacing)
        {
            _count = Mathf.Min(count, _pips.Length);
            _filled = -1;
            for (int i = 0; i < _pips.Length; i++)
            {
                bool used = i < _count;
                Draw.Show(_pips[i], used);
                _pop[i] = -1f;
                if (!used) continue;
                _pips[i].rectTransform.anchoredPosition = center + new Vector2((i - (_count - 1) * 0.5f) * spacing, 0f);
                _pips[i].rectTransform.localScale = Vector3.one;
            }
        }

        /// <summary>Colours the first <paramref name="filled"/> pips; newly filled ones pop.</summary>
        public void Set(int filled, Color full, Color empty)
        {
            if (_filled >= 0 && filled > _filled)
            {
                for (int i = _filled; i < filled && i < _count; i++) _pop[i] = 0f;
            }

            _filled = filled;
            for (int i = 0; i < _count; i++) _pips[i].color = i < filled ? full : empty;
        }

        public void Paint(int index, Color color)
        {
            if (index >= 0 && index < _count) _pips[index].color = color;
        }

        public void Pop(int index)
        {
            if (index >= 0 && index < _count) _pop[index] = 0f;
        }

        public void Tick(float dt)
        {
            for (int i = 0; i < _count; i++)
            {
                if (_pop[i] < 0f) continue;
                _pop[i] += dt;
                float k = Mathf.Clamp01(_pop[i] / 0.25f);
                float s = 1f + 0.5f * Mathf.Sin(k * Mathf.PI);
                _pips[i].rectTransform.localScale = new Vector3(s, s, 1f);
                if (k >= 1f) _pop[i] = -1f;
            }
        }
    }
}
