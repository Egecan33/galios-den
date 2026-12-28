using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Game.Audio;
using GaliosDen.Game.Gestures;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.Challenges.Views
{
    /// <summary>
    /// Bomb: a lit bomb flies along a dotted lob toward the hero's feet, the
    /// last 35% of the arc drawn red (the Perfect zone, where it may also
    /// blow up). The line burns away behind it like a fuse. It is drawn where
    /// the rule judges it, with its grab ring around it: a second ring runs
    /// round that one and closes as the Perfect zone begins. An up arrow says
    /// what to do: press on it and flick up. The marked spot on the floor
    /// fills up to the moment of the blast. Sent back, the bomb flies into
    /// the enemy and bursts there; left alone, it explodes on the spot.
    /// </summary>
    public sealed class BombView : ChallengeView
    {
        private const int PathSamples = 28;
        private const float FlySeconds = 0.32f;
        private const float LandingRadius = 120f;

        /// <summary>The landing mark lies on the floor: a circle drawn flat.</summary>
        private const float Flat = 0.42f;

        /// <summary>The bomb's own colour under its bright outline.</summary>
        private static readonly Color Iron = new Color(0.2f, 0.14f, 0.27f);

        private LineGraphic _path;
        private LineGraphic _redPath;
        private LineGraphic _redEdge;
        private RectTransform _floor;
        private ArcGraphic _landing;
        private ArcGraphic _landingFill;
        private RectTransform _bombRoot;
        private Image _halo;
        private ArcGraphic _grab;
        private ArcGraphic _ready;
        private Image _outline;
        private Image _bomb;
        private Image _gleam;
        private Image _spark;
        private Image _arrowEdge;
        private Image _arrow;
        private RingBursts _bursts;
        private RingBursts _marks;
        private int _burnt;
        private int _redFrom;

        private BombAttack _bombAttack;
        private Vector2 _landingAt;
        private float _fly = -1f;
        private Vector2 _flyFrom;
        private bool _flyPerfect;
        private bool _exploded;

        public override InputKind Input => InputKind.Flick;

        public override Vector2? KeyboardAim
        {
            get
            {
                if (_bombAttack == null) return null;
                var p = _bombAttack.CurrentPosition;
                return new Vector2((float)p.X, (float)p.Y);
            }
        }

        /// <summary>Over the top of the lob: the bomb comes out from under the words at once and falls clear of them.</summary>
        public override Vector2? PillAnchor => new Vector2(0f, 560f);

        /// <summary>Over the bomb, but never so high that the words would push the pill up.</summary>
        public override Vector2 JudgeAnchor
        {
            get
            {
                if (_bombAttack == null) return base.JudgeAnchor;
                var at = ActionSpace.ToStage(_bombAttack.CurrentPosition);
                return new Vector2(at.x, Mathf.Min(at.y + 190f, 270f));
            }
        }

        protected override void OnBuild()
        {
            _path = Draw.Line(Back, "Path", 8f, Color.white, PathSamples + 2);
            _path.Dash = 14f;
            _path.Gap = 16f;
            _redEdge = Draw.Line(Back, "RedEdge", 24f, Color.white, PathSamples + 2);
            _redPath = Draw.Line(Back, "RedZone", 14f, Color.white, PathSamples + 2);
            _redPath.Dash = 26f;
            _redPath.Gap = 9f;

            _floor = Draw.Group(Cues, "Floor");
            _floor.localScale = new Vector3(1f, Flat, 1f);
            _landingFill = Draw.Arc(_floor, "Fill", LandingRadius, 6f, Color.white);
            _landing = Draw.Arc(_floor, "Landing", LandingRadius, 11f, Color.white);
            _landing.Dashes = 12;
            _landing.DashFill = 0.62f;
            _landing.Halo = 6f;
            _marks = new RingBursts(_floor, "Mark", 3);

            _bombRoot = Draw.Group(Cues, "Bomb");
            _halo = Draw.Image(_bombRoot, "Halo", ChallengeSprites.SoftDot, Color.white, Vector2.zero, new Vector2(300f, 300f));
            _grab = Draw.Arc(_bombRoot, "Grab", 110f, 4f, Color.white);
            _grab.Halo = 5f;
            _ready = Draw.Arc(_bombRoot, "Ready", 110f, 10f, Color.white);
            _ready.Halo = 5f;
            _outline = Draw.Image(_bombRoot, "Outline", ChallengeSprites.Bomb, Color.white, Vector2.zero, new Vector2(154f, 154f));
            _bomb = Draw.Image(_bombRoot, "Body", ChallengeSprites.Bomb, Color.white, Vector2.zero, new Vector2(132f, 132f));
            _spark = Draw.Image(_bomb.rectTransform, "Fuse", ChallengeSprites.Sparkle, Color.white, new Vector2(30f, 50f), new Vector2(76f, 76f));
            _gleam = Draw.Image(_bombRoot, "Gleam", ChallengeSprites.SoftDot, Color.white, new Vector2(-20f, 14f), new Vector2(58f, 58f));
            _arrowEdge = Draw.Image(_bombRoot, "FlickEdge", ChallengeSprites.Arrow, Color.white, new Vector2(0f, 160f), new Vector2(126f, 126f));
            _arrow = Draw.Image(_bombRoot, "Flick", ChallengeSprites.Arrow, Color.white, new Vector2(0f, 160f), new Vector2(102f, 102f));
            _bursts = new RingBursts(Cues, "Burst", 5);
        }

        protected override void OnBind()
        {
            _bombAttack = (BombAttack)Challenge;
            _fly = -1f;
            _exploded = false;
            _burnt = 0;
            _bursts.Clear();
            _marks.Clear();

            // The lob, sampled once: grey until the red zone, red after it.
            _path.Clear();
            _redPath.Clear();
            _redEdge.Clear();
            _redFrom = -1;
            double flight = _bombAttack.FlightTime;
            double red = _bombAttack.RedZoneStartsAt;
            for (int i = 0; i <= PathSamples; i++)
            {
                double t = flight * i / PathSamples;
                var at = ActionSpace.ToStage(_bombAttack.BombPosition(t));
                if (t <= red + flight / PathSamples) _path.Add(at);
                if (t < red - flight / PathSamples) continue;
                if (_redFrom < 0) _redFrom = i;
                _redPath.Add(at);
                _redEdge.Add(at);
            }

            _path.color = ChallengeTheme.Fade(Theme.Ivory, 0.6f);
            _redPath.Width = Sense.EagleEye ? 19f : 14f;
            _redEdge.Width = _redPath.Width + 10f;
            _redPath.color = ChallengeTheme.Fade(Theme.Danger, Sense.EagleEye ? 1f : 0.85f);
            _redEdge.color = ChallengeTheme.Halo;
            _landingAt = ActionSpace.ToStage(_bombAttack.BombPosition(flight));
            _floor.anchoredPosition = _landingAt;
            _landing.color = ChallengeTheme.Fade(Theme.Danger, 0.8f);
            _landingFill.color = ChallengeTheme.Fade(Theme.Danger, 0f);

            _grab.Radius = ActionSpace.Radius(_bombAttack.GrabDistance);
            _ready.Radius = _grab.Radius;
            _bomb.rectTransform.localScale = Vector3.one;
            Draw.Show(_bombRoot, true);
            _bombRoot.anchoredPosition = ActionSpace.ToStage(_bombAttack.CurrentPosition);
            S.Feedback.Play(Sfx.Swing, 0.35f, 0.75f);
            S.Feedback.EnemyStrike(0.6f);
        }

        protected override void OnTick(float dt)
        {
            _bursts.Tick(dt);
            _marks.Tick(dt);
            if (_bombAttack == null) return;

            if (_fly >= 0f)
            {
                TickFly(dt);
                return;
            }

            if (_exploded) return;

            float p = (float)_bombAttack.Progress;
            bool red = _bombAttack.InRedZone;
            float reveal = Sense.CueAlpha(p);
            var at = ActionSpace.ToStage(_bombAttack.CurrentPosition);
            _bombRoot.anchoredPosition = at;

            Burn(p);

            // The bomb spins as it flies and grows as it comes closer, more so in the red zone.
            float throb = 0.5f + 0.5f * Mathf.Sin(Age * (red ? 26f : 12f));
            float swell = 0.66f + 0.42f * p + (red && !Sense.ReducedMotion ? 0.05f * throb : 0f);
            Spin(-Age * 220f, swell);
            float shown = Mathf.Lerp(0.35f, 1f, reveal);
            Draw.Alpha(_outline, red ? Color.Lerp(Theme.Danger, Theme.GoldPale, 0.35f * throb) : Theme.Ivory, shown);
            Draw.Alpha(_bomb, red ? Color.Lerp(Theme.Pick(Iron), Theme.Danger, 0.35f * throb) : Theme.Pick(Iron), shown);
            Draw.Alpha(_gleam, Theme.Ivory, 0.5f * shown);
            Draw.Alpha(_halo, red ? Theme.Danger : Theme.Ember, (0.3f + 0.2f * throb) * shown);
            float flicker = 0.85f + 0.35f * Mathf.Sin(Age * 41f) * Mathf.Sin(Age * 17f);
            _spark.rectTransform.localScale = new Vector3(flicker, flicker, 1f);
            _spark.rectTransform.localEulerAngles = new Vector3(0f, 0f, Age * 300f);
            _spark.color = Color.Lerp(Theme.Ember, Theme.GoldPale, throb);

            // The ring runs round the grab ring and closes as the Perfect zone begins.
            bool grabbed = _bombAttack.IsGrabbed;
            _grab.Dashes = grabbed ? 0 : 12;
            _grab.Thickness = grabbed ? 8f : 5f;
            Draw.Alpha(_grab, grabbed ? Theme.Gold : Theme.Ivory, reveal * (grabbed ? 1f : 0.5f));
            float until = Mathf.Clamp01((float)(_bombAttack.Elapsed / _bombAttack.RedZoneStartsAt));
            _ready.Sweep = 360f * until;
            _ready.Thickness = red ? 13f + 4f * throb : 9f;
            Draw.Alpha(_ready, red ? Theme.Gold : Theme.GoldPale, reveal * (red ? 1f : 0.85f));

            // The arrow waits until the bomb is out from under the words.
            float clear = Mathf.Clamp01((330f - at.y) / 70f);
            float bob = Sense.ReducedMotion ? 0f : Mathf.Abs(Mathf.Sin(Age * 8f)) * 20f;
            float arrowScale = red ? 1.25f : 1f;
            var arrowAt = new Vector2(0f, _grab.Radius + 58f + bob);
            _arrow.rectTransform.anchoredPosition = arrowAt;
            _arrowEdge.rectTransform.anchoredPosition = arrowAt;
            _arrow.rectTransform.localScale = new Vector3(arrowScale, arrowScale, 1f);
            _arrowEdge.rectTransform.localScale = _arrow.rectTransform.localScale;
            Draw.Alpha(_arrow, red ? Theme.Gold : Theme.GoldPale, reveal * clear);
            Draw.Alpha(_arrowEdge, ChallengeTheme.Obsidian, reveal * clear);

            // The spot fills to its rim by the time the bomb is down.
            Draw.Alpha(_path, Theme.Ivory, 0.6f * reveal);
            _landingFill.SetDisc(Mathf.Max(4f, (LandingRadius - 8f) * p));
            Draw.Alpha(_landingFill, Theme.Danger, (0.3f + 0.25f * p) * reveal);
            Draw.Alpha(_landing, Theme.Danger, (0.7f + 0.3f * throb * p) * reveal);
        }

        /// <summary>The line behind the bomb is burnt.</summary>
        private void Burn(float p)
        {
            int passed = Mathf.FloorToInt(p * PathSamples);
            while (_burnt < passed)
            {
                _burnt++;
                _path.TrimTail(1);
                if (_burnt <= _redFrom) continue;
                _redPath.TrimTail(1);
                _redEdge.TrimTail(1);
            }
        }

        private void Spin(float angle, float scale)
        {
            var turn = new Vector3(0f, 0f, angle);
            var size = new Vector3(scale, scale, 1f);
            _bomb.rectTransform.localEulerAngles = turn;
            _bomb.rectTransform.localScale = size;
            _outline.rectTransform.localEulerAngles = turn;
            _outline.rectTransform.localScale = size;
            _gleam.rectTransform.localScale = size;
        }

        private void TickFly(float dt)
        {
            _fly += dt;
            float k = Mathf.Clamp01(_fly / FlySeconds);
            var to = S.EnemyStage;
            var at = Vector2.Lerp(_flyFrom, to, Draw.EaseOutCubic(k)) + new Vector2(0f, Mathf.Sin(k * Mathf.PI) * 120f);
            _bombRoot.anchoredPosition = at;
            Spin(Age * 900f, Mathf.Lerp(1.1f, 0.7f, k));
            Draw.Alpha(_grab, Theme.Gold, 0f);
            Draw.Alpha(_ready, Theme.Gold, 0f);
            Draw.Alpha(_arrow, Theme.Gold, 0f);
            Draw.Alpha(_arrowEdge, Theme.Gold, 0f);
            HidePath(Mathf.Max(0f, 1f - 3f * k));
            if (k < 1f) return;

            // It lands on the enemy.
            _fly = -1f;
            _exploded = true;
            Draw.Show(_bombRoot, false);
            _bursts.Fire(to, 30f, _flyPerfect ? 260f : 190f, _flyPerfect ? Theme.Gold : Theme.Ember, 0.45f, _flyPerfect ? 18f : 12f);
            _bursts.Fire(to, 20f, 140f, Theme.GoldPale, 0.3f, 8f);
            if (_flyPerfect) _bursts.Rays(to, 90f, 280f, Theme.GoldPale, 14, 0.42f, 70f);
            S.Feedback.Play(Sfx.Slam, 0.7f, _flyPerfect ? 0.9f : 1.05f);
            if (Context.DriveEnemy && Context.Enemy != null && Context.Enemy.Alive) Context.Enemy.TakeHit(_flyPerfect, Theme.Ember);
        }

        protected override void OnGesture(in GestureEvent e)
        {
            if (_bombAttack == null || _bombAttack.IsDone || e.Action.Kind != ActionKind.Press) return;
            if (_bombAttack.CurrentPosition.DistanceTo(e.Action.X, e.Action.Y) <= _bombAttack.GrabDistance)
                S.Feedback.Play(Sfx.Click, 0.4f, 1.2f);
        }

        protected override void OnJudged(ChallengeVerdict verdict, int index)
        {
            if (verdict.Landed)
            {
                _flyFrom = _bombRoot.anchoredPosition;
                _flyPerfect = verdict.Judgement == StrikeJudgement.Perfect;
                _fly = 0f;
                _bursts.Fire(_flyFrom, 40f, _flyPerfect ? 200f : 150f, _flyPerfect ? Theme.Gold : Theme.Ivory, 0.3f, 10f);
                return;
            }

            // It went off at the hero's feet.
            _exploded = true;
            Draw.Show(_bombRoot, false);
            HidePath(0f);
            _bursts.Fire(_landingAt, 40f, 250f, Theme.Ember, 0.4f, 26f);
            _bursts.Rays(_landingAt, 60f, 280f, Theme.GoldPale, 12, 0.36f, 80f);
            _marks.Fire(Vector2.zero, LandingRadius, 330f, Theme.Danger, 0.5f, 26f);
            S.Feedback.Play(Sfx.Slam, 0.8f, 0.8f);
        }

        private void HidePath(float alpha)
        {
            Draw.Alpha(_path, Theme.Ivory, 0.6f * alpha);
            Draw.Alpha(_redPath, Theme.Danger, 0.85f * alpha);
            Draw.Alpha(_redEdge, ChallengeTheme.Halo, alpha);
            Draw.Alpha(_landing, Theme.Danger, 0.7f * alpha);
            Draw.Alpha(_landingFill, Theme.Danger, 0.4f * alpha);
        }

        public override bool Describe(ChallengeVerdict verdict, int index, out JudgementStyle style, out string main, out string sub)
        {
            sub = null;
            if (verdict.Landed && verdict.Judgement == StrikeJudgement.Perfect)
            {
                style = JudgementStyle.Perfect;
                main = "PERFECT";
                sub = "SENT BACK";
            }
            else if (verdict.Landed)
            {
                style = JudgementStyle.Parry;
                main = "SENT BACK";
            }
            else
            {
                style = JudgementStyle.Miss;
                main = "BOOM";
            }

            return true;
        }

        protected override float RetireSeconds => 0.55f;

        protected override void OnUnbind()
        {
            _bombAttack = null;
            _fly = -1f;
            _bursts.Clear();
            _marks.Clear();
        }
    }
}
