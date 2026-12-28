using GaliosDen.Core.Combat;
using GaliosDen.Core.Minigames;
using GaliosDen.Game.Audio;
using GaliosDen.Game.Gestures;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.Challenges.Views
{
    /// <summary>
    /// Rat Hole: six holes in two rows, exactly where the rules take the taps,
    /// each with a faint ring for its reach. The rat pops up out of one hole
    /// at a time; tap that hole while it is up. A catch squashes it with a gold
    /// burst, a wrong hole sends it ducking. Catch pips fill toward five (the
    /// third marks a Good chase) and the time runs out along the top.
    /// </summary>
    public sealed class RatChaseView : MinigameView
    {
        private const int Holes = RatChase.HoleCount;
        private const float RiseSeconds = 0.12f;
        private const float DuckSeconds = 0.14f;
        private const float RatSize = 150f;

        /// <summary>A burrow mouth is this wide in the world (see the room builder).</summary>
        private const float BurrowRadius = 0.33f;

        /// <summary>The rat fills its burrow: this much of the mouth's width.</summary>
        private const float RatPerBurrow = 1.9f;

        /// <summary>A finger anywhere on the burrow and its rim counts.</summary>
        private const float ReachPerBurrow = 1.5f;

        /// <summary>DESIGN: three catches is a Good chase.</summary>
        private const int GoodCatches = 3;

        private readonly Image[] _rims = new Image[Holes];
        private readonly Image[] _holes = new Image[Holes];
        private readonly ArcGraphic[] _reach = new ArcGraphic[Holes];
        private readonly Vector2[] _at = new Vector2[Holes];
        private readonly Image[] _rats = new Image[2];
        private PipRow _catches;
        private Image _goodMark;
        private TimeBar _time;
        private RingBursts _bursts;
        private Transform[] _worldHoles;

        private RatChase _chase;
        private int _caught;
        private int _caughtVisit = -1;
        private int _pressHole = -1;
        private int _missVisit = -1;
        private float _squash = -1f;
        private int _squashHole;

        protected override MinigameId Id => MinigameId.RatChase;

        public override KeyboardStyle Keyboard => KeyboardStyle.Spots;

        public override int KeySpots => _chase != null && !_chase.IsDone ? Holes : 0;

        public override KeySign[] KeySigns => KeyCap.Answering(Keyboard, Input, rows: true);

        /// <summary>The middle of the upper row.</summary>
        public override int KeySpotStart => 1;

        public override Vector2 KeySpot(int index) => _at[index];

        public override float KeySpotRadius => _worldHoles != null ? _worldReach * 0.8f : ActionSpace.Radius(0.18);

        public override Vector2 JudgeAnchor => new Vector2(0f, 450f);

        protected override string Subtitle(ChallengeVerdict verdict)
        {
            if (!verdict.Landed) return "THEY GOT AWAY";
            return verdict.Judgement == StrikeJudgement.Perfect ? "ALL FIVE" : "CAUGHT ENOUGH";
        }

        protected override void OnBuild()
        {
            for (int h = 0; h < Holes; h++)
            {
                var at = ActionSpace.ToStage(RatChase.HolePosition(h));
                _at[h] = at;
                _reach[h] = Draw.Arc(Back, "Reach" + h, (float)ActionSpace.Radius(0.18), 3f, Color.white);
                _reach[h].rectTransform.anchoredPosition = at;
                _rims[h] = Draw.Image(Back, "Rim" + h, ChallengeSprites.Dot, Color.white, at + new Vector2(0f, -36f), new Vector2(214f, 96f));
                _holes[h] = Draw.Image(Back, "Hole" + h, ChallengeSprites.Dot, Color.white, at + new Vector2(0f, -40f), new Vector2(192f, 78f));
            }

            for (int i = 0; i < _rats.Length; i++)
            {
                _rats[i] = Draw.Image(Cues, "Rat" + i, ChallengeSprites.Rat, Color.white, Vector2.zero, new Vector2(RatSize, RatSize));
                _rats[i].rectTransform.pivot = new Vector2(0.5f, 0f);
                _rats[i].gameObject.SetActive(false);
            }

            _catches = new PipRow(Back, "Catch", RatChase.CatchesNeeded, ChallengeSprites.Dot, 46f);
            _goodMark = Draw.Image(Back, "GoodMark", ChallengeSprites.Diamond, Color.white, Vector2.zero, new Vector2(22f, 22f));
            // As wide as the gap between the stone rims of the two top burrows.
            _time = new TimeBar(Cues, "Time", new Vector2(0f, 490f), 264f, 18f);
            _bursts = new RingBursts(Cues, "Burst", 6);
        }

        protected override void OnBind()
        {
            _chase = (RatChase)Challenge;
            var room = Room;
            _worldHoles = room != null ? room.Holes : null;
            _caught = _chase.Catches;
            _caughtVisit = -1;
            _pressHole = -1;
            _missVisit = -1;
            _squash = -1f;
            _bursts.Clear();
            for (int h = 0; h < Holes; h++)
            {
                _reach[h].color = ChallengeTheme.Fade(Theme.Ivory, 0.22f);
                _rims[h].color = ChallengeTheme.Fade(Theme.Ivory, 0.35f);
                _holes[h].color = new Color(0.02f, 0.01f, 0.03f, 0.92f);
            }

            PlaceHoles();
            for (int i = 0; i < _rats.Length; i++) _rats[i].gameObject.SetActive(false);
            const float pipsY = 562f; // the rule plate with two lines ends at 583; the time bar runs under the pips, between the top burrows
            const float spacing = 62f;
            _catches.Layout(RatChase.CatchesNeeded, new Vector2(0f, pipsY), spacing);
            _catches.Set(_caught, Theme.Gold, ChallengeTheme.Fade(Theme.Ivory, 0.28f));
            _goodMark.rectTransform.anchoredPosition = new Vector2((GoodCatches - 1 - (RatChase.CatchesNeeded - 1) * 0.5f) * spacing, pipsY - 42f);
            _goodMark.color = ChallengeTheme.Fade(Theme.Ivory, 0.7f);
            _time.Set(1f, Theme.Ivory);
        }

        /// <summary>
        /// In a room the holes the player sees are the world's: the targets sit
        /// on them and <see cref="MapInput"/> turns a touch there into the
        /// rule's hole. With no room they sit where the rules judge.
        /// </summary>
        private void PlaceHoles()
        {
            bool world = _worldHoles != null && _worldHoles.Length >= Holes;
            MeasureBurrow();
            for (int h = 0; h < Holes; h++)
            {
                var rule = ActionSpace.ToStage(RatChase.HolePosition(h));
                var at = world ? Anchor(_worldHoles[h], rule) : rule;
                _at[h] = at;
                _reach[h].rectTransform.anchoredPosition = at;
                _reach[h].Radius = world ? _worldReach : (float)ActionSpace.Radius(0.18);
                // In a room the burrow itself shows where to tap.
                Draw.Show(_reach[h], !world);
                _rims[h].rectTransform.anchoredPosition = at + new Vector2(0f, -36f);
                _holes[h].rectTransform.anchoredPosition = at + new Vector2(0f, -40f);
                Draw.Show(_rims[h], !world);
                Draw.Show(_holes[h], !world);
            }
        }

        /// <summary>How far from a world burrow's centre a touch still taps it, in stage units.</summary>
        private float _worldReach = 120f;

        /// <summary>The rat's size on the stage: <see cref="RatSize"/> on the flat board, the burrow's own size in a room.</summary>
        private float _ratSize = RatSize;

        /// <summary>
        /// How big a burrow is on the stage right now. The camera eases into the
        /// room and may still be moving when the chase binds, so this (and the
        /// targets) follow it every frame.
        /// </summary>
        private void MeasureBurrow()
        {
            _ratSize = RatSize;
            _worldReach = 120f;
            var camera = S.Stage.WorldCamera;
            if (_worldHoles == null || _worldHoles.Length == 0 || _worldHoles[0] == null || camera == null) return;
            var centre = _worldHoles[0].position;
            if (!S.Stage.WorldToStage(centre, out var a) || !S.Stage.WorldToStage(centre + camera.transform.right * BurrowRadius, out var b)) return;
            float radius = (b - a).magnitude;
            if (radius < 8f) return;
            _ratSize = Mathf.Clamp(radius * RatPerBurrow, 90f, 420f);
            _worldReach = Mathf.Clamp(radius * ReachPerBurrow, 90f, 320f);
        }

        public override PlayerAction MapInput(in GestureEvent e)
        {
            if (e.Injected || _worldHoles == null || e.Action.Kind != ActionKind.Press) return e.Action;
            int best = -1;
            float bestDistance = _worldReach * _worldReach;
            for (int h = 0; h < Holes; h++)
            {
                float d = (e.Stage - _at[h]).sqrMagnitude;
                if (d >= bestDistance) continue;
                bestDistance = d;
                best = h;
            }

            if (best < 0) return PlayerAction.Press(0, 0.95); // nowhere near a hole: a miss, wherever the rule's holes are
            var hole = RatChase.HolePosition(best);
            return PlayerAction.Press(hole.X, hole.Y);
        }

        protected override void OnTick(float dt)
        {
            _bursts.Tick(dt);
            _catches.Tick(dt);
            if (_chase == null || Challenge == null) return;
            // The targets ride the world's burrows whatever the camera does.
            if (_worldHoles != null) PlaceHoles();
            double now = _chase.Elapsed;
            int? visitIndex = _chase.VisitAt(now);

            if (_chase.Catches != _caught)
            {
                _caught = _chase.Catches;
                _catches.Set(_caught, Theme.Gold, ChallengeTheme.Fade(Theme.Ivory, 0.28f));
                if (visitIndex.HasValue)
                {
                    _caughtVisit = visitIndex.Value;
                    Caught(_chase.Visits[_caughtVisit].Hole);
                }
            }

            // A spent visit that was not a catch: the rat saw the wrong hole tapped and ducks.
            if (visitIndex.HasValue && visitIndex.Value != _caughtVisit && visitIndex.Value != _missVisit && !_chase.IsRatUp(now))
            {
                _missVisit = visitIndex.Value;
                S.Feedback.Play(Sfx.Whiff, 0.35f, 1.3f);
                if (_pressHole >= 0) _bursts.Fire(_at[_pressHole], 30f, 110f, ChallengeTheme.Fade(Theme.Miss, 0.7f), 0.25f, 6f);
            }

            DrawRat(now, visitIndex);

            if (_squash >= 0f)
            {
                _squash += dt;
                if (_squash > 0.25f) _squash = -1f;
            }

            float left = _chase.Duration > 0 ? 1f - (float)(now / _chase.Duration) : 0f;
            _time.Set(left, left < 0.2f ? Theme.Amber : Theme.Ivory);
        }

        private void DrawRat(double now, int? visitIndex)
        {
            Draw.Show(_rats[1], _squash >= 0f);
            if (_squash >= 0f)
            {
                // The caught rat flattens into its hole.
                var rat = _rats[1];
                float k = Mathf.Clamp01(_squash / 0.25f);
                float squashSize = _ratSize / RatSize;
                rat.rectTransform.anchoredPosition = _at[_squashHole] + new Vector2(0f, -40f * squashSize);
                rat.rectTransform.localScale = new Vector3((1f + 0.4f * k) * squashSize, (1f - 0.8f * k) * squashSize, 1f);
                Draw.Alpha(rat, Theme.GoldPale, 1f - k);
            }

            float rise = 0f;
            int hole = 0;
            if (visitIndex.HasValue && visitIndex.Value != _caughtVisit)
            {
                var visit = _chase.Visits[visitIndex.Value];
                hole = visit.Hole;
                float t = (float)(now - visit.StartsAt);
                float end = (float)(visit.EndsAt - now);
                rise = Mathf.Min(Mathf.Clamp01(t / RiseSeconds), Mathf.Clamp01(end / DuckSeconds));
                if (visitIndex.Value == _missVisit) rise *= 0.35f;
            }

            Draw.Show(_rats[0], rise > 0.01f);
            if (rise <= 0.01f) return;
            var r = _rats[0];
            float e = Draw.EaseOutBack(rise);
            float size = _ratSize / RatSize;
            r.rectTransform.anchoredPosition = _at[hole] + new Vector2(0f, (-44f + 20f * e) * size);
            r.rectTransform.localScale = new Vector3((0.75f + 0.25f * e) * size, Mathf.Max(0.05f, e) * size, 1f);
            // The Gold Rat: gold on the dark of its burrow.
            Draw.Alpha(r, _worldHoles != null ? Theme.Gold : Theme.Ivory, Mathf.Clamp01(rise * 1.5f));
        }

        private void Caught(int hole)
        {
            _squash = 0f;
            _squashHole = hole;
            _bursts.Fire(_at[hole], 40f, 170f, Theme.Gold, 0.35f, 12f);
            _bursts.Fire(_at[hole], 20f, 100f, Theme.GoldPale, 0.25f, 6f);
            S.Feedback.Play(Sfx.Hit, 0.7f, 1f + 0.05f * _caught);
            S.Feedback.Note(Mathf.Min(7, _caught + 1), 0.55f);
            if (_worldHoles != null && hole < _worldHoles.Length) Light(_worldHoles[hole], Theme.Gold, 1f);
        }

        protected override void OnGesture(in GestureEvent e)
        {
            if (e.Action.Kind != ActionKind.Press) return;
            var a = MapInput(e);
            int? hole = RatChase.HoleAt(a.X, a.Y);
            _pressHole = hole.HasValue ? hole.Value : -1;
        }

        protected override void OnJudged(ChallengeVerdict verdict, int index)
        {
            base.OnJudged(verdict, index);
            var c = verdict.Judgement == StrikeJudgement.Perfect ? Theme.Gold : verdict.Landed ? Theme.Ivory : Theme.Danger;
            _bursts.Fire(new Vector2(0f, 0f), 120f, 460f, c, 0.45f, 14f);
        }

        protected override void OnUnbind()
        {
            _chase = null;
            _worldHoles = null;
            _bursts.Clear();
            for (int i = 0; i < _rats.Length; i++) _rats[i].gameObject.SetActive(false);
        }
    }
}
