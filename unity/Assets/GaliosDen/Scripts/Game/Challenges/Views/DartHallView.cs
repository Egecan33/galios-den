using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Minigames;
using GaliosDen.Game.Audio;
using GaliosDen.Game.Gestures;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.Challenges.Views
{
    /// <summary>
    /// Dart Gallery: a thin guard ring in the middle and a slot on each of the
    /// four sides. A slot flashes and its dart flies in at a steady pace, so
    /// the distance left is the time left. A chevron on the ring shows the
    /// swipe that knocks it away (toward the dart, or its mirror for a
    /// Mirror-Handed heir). A knocked dart spins back out; one that lands
    /// shakes the ring red; a dart the guard was opened to turns red and can
    /// no longer be stopped. Pips keep the count.
    /// </summary>
    public sealed class DartHallView : MinigameView
    {
        private const int MaxDarts = 9;
        private const float Reach = 455f;
        private const float GuardRadius = 96f;
        private const float DartLength = 210f;
        private const float FlyOffSeconds = 0.32f;
        private const float PipsY = 566f;

        private static readonly SwipeDirection[] Sides =
            { SwipeDirection.Left, SwipeDirection.Right, SwipeDirection.Up, SwipeDirection.Down };

        private RectTransform _backRoot;
        private RectTransform _cueRoot;
        private ArcGraphic _guard;
        private ArcGraphic _parry;
        private Image _shield;
        private readonly Image[] _slots = new Image[4];
        private readonly float[] _slotFlash = new float[4];
        private readonly Image[] _darts = new Image[MaxDarts];
        private readonly Image[] _streaks = new Image[MaxDarts];
        private readonly Image[] _hints = new Image[MaxDarts];
        private readonly DartFate[] _seen = new DartFate[MaxDarts];
        private readonly bool[] _launched = new bool[MaxDarts];
        private readonly bool[] _open = new bool[MaxDarts];
        private readonly float[] _settledAge = new float[MaxDarts];
        private readonly Vector2[] _settledAt = new Vector2[MaxDarts];
        private PipRow _pips;
        private RingBursts _bursts;

        private DartHall _hall;
        private Vector2 _center;
        private float _shake = -1f;
        private float _parryAge = -1f;

        protected override MinigameId Id => MinigameId.DartHall;

        public override Vector2 JudgeAnchor => _center + new Vector2(0f, 250f);

        /// <summary>Each launch whooshes as its side's slot flashes; the music steps back while darts fly.</summary>
        public override bool Listening => _hall != null && !_hall.IsDone;

        protected override float RetireSeconds => 0.45f;

        protected override string Subtitle(ChallengeVerdict verdict)
        {
            if (!verdict.Landed) return verdict.Hits + " DARTS HIT";
            return verdict.Judgement == StrikeJudgement.Perfect ? "NOT A SCRATCH" : verdict.Hits == 1 ? "ONE GOT THROUGH" : "TWO GOT THROUGH";
        }

        protected override void OnBuild()
        {
            _backRoot = Draw.Group(Back, "Gallery");
            _cueRoot = Draw.Group(Cues, "Gallery");
            for (int s = 0; s < Sides.Length; s++)
            {
                var heading = GestureInput.Heading(Sides[s]);
                bool wall = Sides[s] == SwipeDirection.Left || Sides[s] == SwipeDirection.Right;
                _slots[s] = Draw.Sliced(_backRoot, "Slot" + s, Color.white, heading * (Reach + 44f), wall ? new Vector2(26f, 130f) : new Vector2(130f, 26f));
            }

            _guard = Draw.Arc(_backRoot, "Guard", GuardRadius, ChallengeTheme.StrokeThin, Color.white);
            _guard.Halo = ChallengeTheme.HaloPad;
            _shield = Draw.Image(_backRoot, "Shield", ChallengeSprites.Shield, Color.white, Vector2.zero, new Vector2(86f, 86f));
            _parry = Draw.Arc(_cueRoot, "Parry", GuardRadius + 20f, ChallengeTheme.StrokeBold, Color.white);
            _parry.Halo = ChallengeTheme.HaloPad;
            _parry.Sweep = 96f;
            for (int i = 0; i < MaxDarts; i++)
            {
                _streaks[i] = Draw.Image(_cueRoot, "Streak" + i, ChallengeSprites.Gradient, Color.white, Vector2.zero, new Vector2(18f, DartLength * 1.1f));
                _streaks[i].rectTransform.pivot = new Vector2(0.5f, 0f); // the opaque end sits on the dart, the fade trails behind
                _darts[i] = Draw.Image(_cueRoot, "Dart" + i, ChallengeSprites.Dart, Color.white, Vector2.zero, new Vector2(DartLength * 0.5f, DartLength));
                _hints[i] = Draw.Image(_cueRoot, "Hint" + i, ChallengeSprites.Chevron, Color.white, Vector2.zero, new Vector2(84f, 84f));
            }

            _pips = new PipRow(Back, "Dart", MaxDarts, ChallengeSprites.Diamond, 34f);
            _bursts = new RingBursts(_cueRoot, "Burst", 6);
        }

        protected override void OnBind()
        {
            _hall = (DartHall)Challenge;
            Place();
            _shake = -1f;
            _parryAge = -1f;
            _bursts.Clear();
            Draw.Show(_parry, false);
            for (int s = 0; s < Sides.Length; s++) _slotFlash[s] = -1f;
            for (int i = 0; i < MaxDarts; i++)
            {
                _seen[i] = DartFate.Flying;
                _launched[i] = false;
                _open[i] = false;
                _settledAge[i] = -1f;
                Draw.Show(_darts[i], false);
                Draw.Show(_streaks[i], false);
                Draw.Show(_hints[i], false);
            }

            _guard.color = ChallengeTheme.Fade(Theme.Ivory, 0.8f);
            _shield.color = ChallengeTheme.Fade(Theme.Ivory, 0.6f);
            _pips.Layout(_hall.Darts.Count, new Vector2(0f, PipsY), 52f);
            _pips.Set(0, Theme.Gold, ChallengeTheme.Fade(Theme.Ivory, 0.28f));
        }

        private static int SideIndex(SwipeDirection side)
        {
            for (int s = 0; s < Sides.Length; s++)
            {
                if (Sides[s] == side) return s;
            }

            return 0;
        }

        /// <summary>Keeps the guard on the room's niche: the camera may still be settling, or shaking, while the darts fly.</summary>
        private void Place()
        {
            var room = Room;
            _center = RoomPoint(room != null ? room.Anchor("Guard") : null, new Vector2(0f, -60f));
            _backRoot.anchoredPosition = _center;
            _cueRoot.anchoredPosition = _center;
        }

        protected override void OnTick(float dt)
        {
            _bursts.Tick(dt);
            _pips.Tick(dt);
            if (_hall == null || Challenge == null) return;
            Place();
            double now = _hall.Elapsed;
            int nearest = -1;
            for (int i = 0; i < _hall.Darts.Count; i++)
            {
                var dart = _hall.Darts[i];
                var fate = _hall.Fates[i];
                if (!_launched[i] && now >= dart.ShownAt)
                {
                    _launched[i] = true;
                    _slotFlash[SideIndex(dart.Side)] = 0f;
                    S.Feedback.Play(Sfx.Swing, CueLevels.DartLaunch, CueLevels.DartLaunchPitch);
                    Pulse(SideIndex(dart.Side));
                }

                if (fate != _seen[i]) Settle(i, dart, fate);
                if (!_open[i] && _hall.IsOpenTo(i))
                {
                    // A swipe the wrong way: this one is coming through.
                    _open[i] = true;
                    _shake = 0f;
                    S.Feedback.Play(Sfx.Whiff, 0.5f, 0.9f);
                }

                DrawDart(i, dart, fate, now, dt);
                if (nearest < 0 && fate == DartFate.Flying && _launched[i] && !_open[i]) nearest = i;
            }

            DrawGuard(dt, nearest);
            for (int s = 0; s < Sides.Length; s++) DrawSlot(s, dt);
        }

        private Vector2 DartAt(Dart dart, double now)
        {
            float p = Mathf.Clamp01((float)((now - dart.ShownAt) / (dart.ArrivesAt - dart.ShownAt)));
            return GestureInput.Heading(dart.Side) * Mathf.Lerp(Reach, GuardRadius * 0.35f, p);
        }

        private void Settle(int i, Dart dart, DartFate fate)
        {
            _seen[i] = fate;
            _settledAge[i] = 0f;
            _settledAt[i] = DartAt(dart, _hall.Elapsed);
            _pips.Paint(i, fate == DartFate.Deflected ? Theme.Gold : Theme.Danger);
            _pips.Pop(i);
            if (fate == DartFate.Deflected)
            {
                _parryAge = 0f;
                _parry.StartAngle = -Draw.ArrowAngle(dart.Side) - _parry.Sweep * 0.5f;
                _bursts.Fire(_settledAt[i], 26f, 120f, Theme.Gold, 0.3f, 9f);
                S.Feedback.Play(Sfx.Tink, 0.8f, 1f + 0.04f * _hall.Deflected);
                S.Feedback.Play(Sfx.Hit, 0.35f, 1.3f);
                S.Feedback.Note(Mathf.Min(7, _hall.Deflected), 0.45f);
                var room = Room;
                if (room != null) Light(room.Anchor("Guard"), Theme.Gold, 0.9f);
            }
            else
            {
                _shake = 0f;
                _bursts.Fire(Vector2.zero, GuardRadius * 0.6f, GuardRadius * 1.9f, Theme.Danger, 0.35f, 12f);
                S.Feedback.Play(Sfx.Hurt, 0.6f, 1.1f);
                S.Overlay.Flash(Theme.Danger, 0.4f, 0.25f);
                if (!Sense.ReducedMotion && Context.Camera != null) Context.Camera.Shake(0.16f);
            }
        }

        private void DrawDart(int i, Dart dart, DartFate fate, double now, float dt)
        {
            var image = _darts[i];
            var heading = GestureInput.Heading(dart.Side);
            float inward = Draw.ArrowAngle(SweepAttack.Opposite(dart.Side));
            if (fate == DartFate.Flying)
            {
                bool flying = _launched[i];
                Draw.Show(image, flying);
                Draw.Show(_streaks[i], flying);
                Draw.Show(_hints[i], flying && !_open[i]);
                if (!flying) return;
                float age = (float)(now - dart.ShownAt);
                float pop = Mathf.Lerp(0.55f, 1f, Draw.EaseOutBack(age / 0.14f));
                var at = DartAt(dart, now);
                var tint = _open[i] ? Theme.Danger : Theme.Ivory;
                image.rectTransform.anchoredPosition = at;
                image.rectTransform.localEulerAngles = new Vector3(0f, 0f, inward);
                image.rectTransform.localScale = new Vector3(pop, pop, 1f);
                image.color = tint;
                _streaks[i].rectTransform.anchoredPosition = at;
                _streaks[i].rectTransform.localEulerAngles = new Vector3(0f, 0f, inward + 180f);
                Draw.Alpha(_streaks[i], tint, 0.5f * Mathf.Clamp01(age / 0.2f));

                // The swipe that answers it, on the ring's edge at the dart's side.
                var hint = _hints[i];
                float beat = 0.5f + 0.5f * Mathf.Sin(Age * 12f);
                float push = Sense.ReducedMotion ? 0f : 10f * beat;
                hint.rectTransform.anchoredPosition = heading * (GuardRadius + 58f) + GestureInput.Heading(dart.Answer) * push;
                hint.rectTransform.localEulerAngles = new Vector3(0f, 0f, Draw.ArrowAngle(dart.Answer));
                Draw.Alpha(hint, Theme.Gold, 0.65f + 0.35f * beat);
                return;
            }

            Draw.Show(_streaks[i], false);
            Draw.Show(_hints[i], false);
            if (_settledAge[i] < 0f)
            {
                Draw.Show(image, false);
                return;
            }

            _settledAge[i] += dt;
            float k = Mathf.Clamp01(_settledAge[i] / FlyOffSeconds);
            Draw.Show(image, k < 1f);
            if (k >= 1f)
            {
                _settledAge[i] = -1f;
                return;
            }

            if (fate == DartFate.Deflected)
            {
                // Knocked away: back out the way it came, tumbling.
                image.rectTransform.anchoredPosition = _settledAt[i] + heading * (260f * Draw.EaseOutCubic(k)) + new Vector2(heading.y, heading.x) * (70f * k);
                image.rectTransform.localEulerAngles = new Vector3(0f, 0f, inward + (Sense.ReducedMotion ? 0f : 540f * k));
                Draw.Alpha(image, Theme.Gold, 1f - k);
            }
            else
            {
                image.rectTransform.anchoredPosition = _settledAt[i] * (1f - k);
                Draw.Alpha(image, Theme.Danger, 1f - k);
            }
        }

        private void DrawGuard(float dt, int nearest)
        {
            var offset = Vector2.zero;
            if (_shake >= 0f)
            {
                _shake += dt;
                float k = Mathf.Clamp01(_shake / 0.25f);
                if (!Sense.ReducedMotion) offset = new Vector2(Mathf.Sin(_shake * 90f), Mathf.Cos(_shake * 70f)) * (9f * (1f - k));
                _guard.color = Color.Lerp(Theme.Danger, ChallengeTheme.Fade(Theme.Ivory, 0.8f), k);
                if (k >= 1f) _shake = -1f;
            }

            _guard.rectTransform.anchoredPosition = offset;
            _shield.rectTransform.anchoredPosition = offset;
            _shield.color = ChallengeTheme.Fade(nearest >= 0 ? Theme.GoldPale : Theme.Ivory, nearest >= 0 ? 0.95f : 0.6f);

            if (_parryAge < 0f) return;
            _parryAge += dt;
            float p = Mathf.Clamp01(_parryAge / 0.22f);
            Draw.Show(_parry, p < 1f);
            _parry.Radius = GuardRadius + 20f + 26f * Draw.EaseOutCubic(p);
            _parry.color = ChallengeTheme.Fade(Theme.Gold, 1f - p);
            if (p >= 1f) _parryAge = -1f;
        }

        private void DrawSlot(int s, float dt)
        {
            float glow = 0f;
            if (_slotFlash[s] >= 0f)
            {
                _slotFlash[s] += dt;
                glow = 1f - Mathf.Clamp01(_slotFlash[s] / 0.3f);
                if (glow <= 0f) _slotFlash[s] = -1f;
            }

            _slots[s].color = Color.Lerp(ChallengeTheme.Fade(Theme.Ivory, 0.14f), Theme.Amber, glow);
            float scale = 1f + 0.25f * glow;
            _slots[s].rectTransform.localScale = new Vector3(scale, scale, 1f);
        }

        protected override void OnJudged(ChallengeVerdict verdict, int index)
        {
            base.OnJudged(verdict, index);
            var c = verdict.Judgement == StrikeJudgement.Perfect ? Theme.Gold : verdict.Landed ? Theme.Ivory : Theme.Danger;
            _bursts.Fire(Vector2.zero, 120f, 480f, c, 0.45f, 14f);
        }

        protected override void OnUnbind()
        {
            _hall = null;
            _bursts.Clear();
        }
    }
}
