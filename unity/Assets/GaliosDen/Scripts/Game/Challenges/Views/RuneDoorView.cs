using System.Collections.Generic;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Minigames;
using GaliosDen.Game.Audio;
using GaliosDen.Game.Gestures;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.Challenges.Views
{
    /// <summary>
    /// Rune Door: three rune slots across the top fill as each rune is
    /// traced. The current rune is drawn with the shared glyph drawer, its
    /// dots exactly where the rules judge them, with the ink under the
    /// finger; its time runs out along a bar with a gold mark where Perfect
    /// ends. Lifting the finger breaks the gold path and the rune starts
    /// over, as the rules say.
    /// </summary>
    public sealed class RuneDoorView : MinigameView
    {
        private const int Slots = 3;
        private const float SlotY = 518f;
        private const float SlotSpacing = 150f;

        /// <summary>DESIGN: a rune done with 40% of its time left is Perfect.</summary>
        private const float PerfectShare = 0.4f;

        private Image _plate;
        private GlyphDrawer _glyph;

        /// <summary>The glyph on show (layout tests read its marks).</summary>
        public GlyphDrawer Glyph => _glyph;

        private readonly ArcGraphic[] _slotRings = new ArcGraphic[Slots];
        private readonly Image[] _slotFills = new Image[Slots];
        private readonly Image[] _slotIcons = new Image[Slots];
        private TextMeshProUGUI _caption;
        private TimeBar _time;
        private RingBursts _bursts;

        private RuneDoor _door;
        private int _rune = -1;
        private bool _down;
        private Vector2 _finger;
        private float _fadeIn;

        protected override MinigameId Id => MinigameId.RuneDoor;

        public override bool TouchTrail => false;

        public override bool SingleFinger => true;

        public override KeyboardStyle Keyboard => KeyboardStyle.Trace;

        public override IReadOnlyList<ActionPoint> KeyPath => _door != null && _door.CurrentRune < _door.Runes.Count ? _door.Runes[_door.CurrentRune].Dots : null;

        public override int KeyPathReached => _door != null ? _door.DotsReached : 0;

        public override Vector2 JudgeAnchor => new Vector2(0f, 470f);

        protected override string Subtitle(ChallengeVerdict verdict) => verdict.Landed ? "THE DOOR OPENS" : "THE SEAL HOLDS";

        protected override void OnBuild()
        {
            _plate = Draw.Sliced(Back, "Plate", Color.white, new Vector2(0f, -18f), new Vector2(840f, 1190f));
            _caption = Draw.Text(S.Ui, Back, "Caption", "", 34f, Color.white, new Vector2(0f, SlotY - 88f), new Vector2(700f, 48f));
            for (int i = 0; i < Slots; i++)
            {
                var at = new Vector2((i - 1) * SlotSpacing, SlotY);
                _slotFills[i] = Draw.Image(Cues, "SlotFill" + i, ChallengeSprites.Dot, Color.white, at, new Vector2(92f, 92f));
                _slotRings[i] = Draw.Arc(Cues, "SlotRing" + i, 50f, 6f, Color.white);
                _slotRings[i].rectTransform.anchoredPosition = at;
                _slotIcons[i] = Draw.Image(Cues, "SlotIcon" + i, ChallengeSprites.Sparkle, Color.white, at, new Vector2(56f, 56f));
            }

            _glyph = new GlyphDrawer(S.Ui, Cues, "Glyph");
            _time = new TimeBar(Cues, "Time", new Vector2(0f, -556f), 660f, 26f);
            for (int i = 0; i < Slots; i++) _slotRings[i].Halo = 4f;
            _bursts = new RingBursts(Cues, "Burst", 8);
        }

        protected override void OnBind()
        {
            _door = (RuneDoor)Challenge;
            _rune = -1;
            _down = false;
            _bursts.Clear();
            _plate.color = ChallengeTheme.Fade(ChallengeTheme.Obsidian, 0.72f);
            _caption.color = Theme.Ivory;
            _time.Mark(PerfectShare, Theme.Gold);
            ShowRune(_door.CurrentRune);
        }

        private void ShowRune(int rune)
        {
            int previous = _rune;
            _rune = rune;
            _down = false;
            _fadeIn = 0f;

            if (previous >= 0 && previous < _door.Runes.Count && rune > previous)
            {
                // The rune just traced rings out at every dot, and its slot lights.
                var dots = _door.Runes[previous].Dots;
                for (int i = 0; i < dots.Count && i < 8; i++)
                    _bursts.Fire(ActionSpace.ToStage(dots[i]), 20f, 110f, ChallengeTheme.Fade(Theme.Gold, 0.9f), 0.4f, 8f);
                if (previous < Slots) _bursts.Fire(_slotFills[previous].rectTransform.anchoredPosition, 40f, 120f, Theme.Gold, 0.4f, 10f);
                S.Feedback.Play(Sfx.Tink, 0.7f, 1.1f + 0.1f * previous);
                S.Feedback.Note(2 + 2 * previous, 0.6f, 1);
                var room = Room;
                if (room != null) Light(room.GlyphCenter, Theme.Gold, 1.6f);
            }

            if (rune < _door.Runes.Count)
            {
                _glyph.Show(_door.Runes[rune], _door.HitRadius, Theme, Sense);
                _caption.SetText(_door.Runes[rune].Name.ToUpperInvariant());
                var room = Room;
                if (room != null && previous < 0) Light(room.GlyphCenter, Theme.Teal, 1.4f);
            }
            else
            {
                _glyph.Hide();
                _caption.SetText(string.Empty);
            }

            for (int i = 0; i < Slots; i++) PaintSlot(i);
        }

        private void PaintSlot(int i)
        {
            bool done = i < _rune;
            bool current = i == _rune;
            _slotFills[i].color = done ? Theme.Gold : ChallengeTheme.Fade(ChallengeTheme.Obsidian, 0.9f);
            _slotRings[i].color = done ? Theme.GoldPale : current ? Theme.Teal : ChallengeTheme.Fade(Theme.Ivory, 0.35f);
            _slotIcons[i].color = done ? ChallengeTheme.Obsidian : current ? Theme.Teal : ChallengeTheme.Fade(Theme.Ivory, 0.3f);
        }

        protected override void OnTick(float dt)
        {
            _bursts.Tick(dt);
            if (_door == null || Challenge == null) return;
            if (_door.CurrentRune != _rune) ShowRune(_door.CurrentRune);

            _fadeIn += dt;
            if (_rune < _door.Runes.Count)
            {
                Vector2? finger = _down ? _finger : (Vector2?)null;
                _glyph.Tick(dt, _door.DotsReached, finger, Mathf.Clamp01(_fadeIn / 0.15f));
                if (_rune < Slots)
                {
                    float pulse = 1f + 0.08f * Mathf.Sin(Age * 6f);
                    _slotRings[_rune].rectTransform.localScale = new Vector3(pulse, pulse, 1f);
                }

                float left = _door.RuneTime > 0 ? (float)(_door.RuneTimeLeft / _door.RuneTime) : 0f;
                _time.Set(left, left >= PerfectShare ? Theme.Gold : left < 0.15f ? Theme.Danger : Theme.Ivory);
            }
            else
            {
                _time.Set(0f, Theme.Ivory);
            }
        }

        protected override void OnGesture(in GestureEvent e)
        {
            switch (e.Action.Kind)
            {
                case ActionKind.Press:
                    _down = true;
                    _finger = e.Stage;
                    break;
                case ActionKind.Move:
                    if (_down) _finger = e.Stage;
                    break;
                case ActionKind.Release:
                    _down = false;
                    break;
            }
        }

        protected override void OnJudged(ChallengeVerdict verdict, int index)
        {
            base.OnJudged(verdict, index);
            if (verdict.Landed)
            {
                for (int i = 0; i < Slots; i++) _bursts.Fire(_slotFills[i].rectTransform.anchoredPosition, 40f, 150f, Theme.Gold, 0.5f, 10f);
                _bursts.Rays(Vector2.zero, 240f, 520f, Theme.GoldPale, 20, 0.6f, 110f);
            }
            else
            {
                _bursts.Fire(Vector2.zero, 120f, 420f, Theme.Danger, 0.45f, 14f);
            }
        }

        protected override void OnUnbind()
        {
            _door = null;
            _down = false;
            _glyph.Hide();
            _bursts.Clear();
            for (int i = 0; i < Slots; i++) _slotRings[i].rectTransform.localScale = Vector3.one;
        }
    }
}
