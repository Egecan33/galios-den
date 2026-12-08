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
    /// blow up). It is drawn where the rule judges it, with its grab ring
    /// around it and an up arrow over it: press on it and flick up. Sent
    /// back, it flies into the enemy and bursts there; left alone, it lands
    /// and explodes on the marked spot.
    /// </summary>
    public sealed class BombView : ChallengeView
    {
        private const int PathSamples = 28;
        private const float FlySeconds = 0.32f;

        private LineGraphic _path;
        private LineGraphic _redPath;
        private ArcGraphic _landing;
        private RectTransform _bombRoot;
        private Image _halo;
        private ArcGraphic _grab;
        private Image _bomb;
        private Image _spark;
        private Image _arrow;
        private RingBursts _bursts;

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

        public override Vector2 JudgeAnchor => _bombAttack != null
            ? ActionSpace.ToStage(_bombAttack.CurrentPosition) + new Vector2(0f, 190f)
            : base.JudgeAnchor;

        protected override void OnBuild()
        {
            _path = Draw.Line(Back, "Path", 8f, Color.white, PathSamples + 2);
            _path.Dash = 14f;
            _path.Gap = 16f;
            _redPath = Draw.Line(Back, "RedZone", 12f, Color.white, PathSamples + 2);
            _landing = Draw.Arc(Back, "Landing", 70f, 6f, Color.white);
            _landing.Dashes = 10;
            _landing.DashFill = 0.55f;

            _bombRoot = Draw.Group(Cues, "Bomb");
            _halo = Draw.Image(_bombRoot, "Halo", ChallengeSprites.SoftDot, Color.white, Vector2.zero, new Vector2(260f, 260f));
            _grab = Draw.Arc(_bombRoot, "Grab", 110f, 4f, Color.white);
            _bomb = Draw.Image(_bombRoot, "Body", ChallengeSprites.Bomb, Color.white, Vector2.zero, new Vector2(124f, 124f));
            _spark = Draw.Image(_bomb.rectTransform, "Fuse", ChallengeSprites.Sparkle, Color.white, new Vector2(26f, 44f), new Vector2(54f, 54f));
            _arrow = Draw.Image(_bombRoot, "Flick", ChallengeSprites.Arrow, Color.white, new Vector2(0f, 160f), new Vector2(90f, 90f));
            _bursts = new RingBursts(Cues, "Burst", 5);
        }

        protected override void OnBind()
        {
            _bombAttack = (BombAttack)Challenge;
            _fly = -1f;
            _exploded = false;
            _bursts.Clear();

            // The lob, sampled once: grey until the red zone, red after it.
            _path.Clear();
            _redPath.Clear();
            double flight = _bombAttack.FlightTime;
            double red = _bombAttack.RedZoneStartsAt;
            for (int i = 0; i <= PathSamples; i++)
            {
                double t = flight * i / PathSamples;
                var at = ActionSpace.ToStage(_bombAttack.BombPosition(t));
                if (t <= red + flight / PathSamples) _path.Add(at);
                if (t >= red - flight / PathSamples) _redPath.Add(at);
            }

            _path.color = ChallengeTheme.Fade(Theme.Ivory, 0.4f);
            _redPath.Width = Sense.EagleEye ? 16f : 12f;
            _redPath.color = ChallengeTheme.Fade(Theme.Danger, Sense.EagleEye ? 0.95f : 0.7f);
            _landingAt = ActionSpace.ToStage(_bombAttack.BombPosition(flight));
            _landing.rectTransform.anchoredPosition = _landingAt;
            _landing.color = ChallengeTheme.Fade(Theme.Danger, 0.6f);

            _grab.Radius = ActionSpace.Radius(_bombAttack.GrabDistance);
            _bomb.rectTransform.localScale = Vector3.one;
            Draw.Show(_bombRoot, true);
            _bombRoot.anchoredPosition = ActionSpace.ToStage(_bombAttack.CurrentPosition);
            S.Feedback.Play(Sfx.Swing, 0.35f, 0.75f);
            S.Feedback.EnemyStrike(0.6f);
        }

        protected override void OnTick(float dt)
        {
            _bursts.Tick(dt);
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

            // The bomb spins as it flies and swells a little as it comes closer.
            _bomb.rectTransform.localEulerAngles = new Vector3(0f, 0f, -Age * 220f);
            float swell = 0.9f + 0.25f * p;
            _bomb.rectTransform.localScale = new Vector3(swell, swell, 1f);
            float throb = 0.5f + 0.5f * Mathf.Sin(Age * (red ? 26f : 12f));
            Color body = red ? Color.Lerp(Theme.Danger, Theme.Ivory, 0.25f * throb) : Theme.Ivory;
            Draw.Alpha(_bomb, body, Mathf.Lerp(0.35f, 1f, reveal));
            Draw.Alpha(_halo, red ? Theme.Danger : Theme.Ember, (0.22f + 0.18f * throb) * Mathf.Lerp(0.35f, 1f, reveal));
            float flicker = 0.75f + 0.35f * Mathf.Sin(Age * 41f) * Mathf.Sin(Age * 17f);
            _spark.rectTransform.localScale = new Vector3(flicker, flicker, 1f);
            _spark.rectTransform.localEulerAngles = new Vector3(0f, 0f, Age * 300f);
            _spark.color = Color.Lerp(Theme.Ember, Theme.GoldPale, throb);

            bool grabbed = _bombAttack.IsGrabbed;
            _grab.Dashes = grabbed ? 0 : 12;
            _grab.Thickness = grabbed ? 7f : 4f;
            Draw.Alpha(_grab, grabbed ? Theme.Gold : Theme.Ivory, reveal * (grabbed ? 1f : 0.45f));

            float bob = Sense.ReducedMotion ? 0f : Mathf.Abs(Mathf.Sin(Age * 8f)) * 18f;
            _arrow.rectTransform.anchoredPosition = new Vector2(0f, 160f + bob);
            float arrowScale = red ? 1.2f : 1f;
            _arrow.rectTransform.localScale = new Vector3(arrowScale, arrowScale, 1f);
            Draw.Alpha(_arrow, red ? Theme.Gold : Theme.GoldPale, reveal * (grabbed || red ? 1f : 0.7f));

            Draw.Alpha(_path, Theme.Ivory, 0.4f * reveal);
            Draw.Alpha(_landing, Theme.Danger, (0.45f + 0.3f * throb * p) * reveal);
        }

        private void TickFly(float dt)
        {
            _fly += dt;
            float k = Mathf.Clamp01(_fly / FlySeconds);
            var to = S.EnemyStage;
            var at = Vector2.Lerp(_flyFrom, to, Draw.EaseOutCubic(k)) + new Vector2(0f, Mathf.Sin(k * Mathf.PI) * 120f);
            _bombRoot.anchoredPosition = at;
            _bomb.rectTransform.localEulerAngles = new Vector3(0f, 0f, Age * 900f);
            float s = Mathf.Lerp(1.1f, 0.7f, k);
            _bomb.rectTransform.localScale = new Vector3(s, s, 1f);
            Draw.Alpha(_grab, Theme.Gold, 0f);
            Draw.Alpha(_arrow, Theme.Gold, 0f);
            Draw.Alpha(_path, Theme.Ivory, 0.4f * (1f - k));
            Draw.Alpha(_redPath, Theme.Danger, 0.7f * (1f - k));
            Draw.Alpha(_landing, Theme.Danger, 0.5f * (1f - k));
            if (k < 1f) return;

            // It lands on the enemy.
            _fly = -1f;
            _exploded = true;
            Draw.Show(_bombRoot, false);
            _bursts.Fire(to, 30f, _flyPerfect ? 260f : 190f, _flyPerfect ? Theme.Gold : Theme.Ember, 0.45f, _flyPerfect ? 18f : 12f);
            _bursts.Fire(to, 20f, 140f, Theme.GoldPale, 0.3f, 8f);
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
            _bursts.Fire(_landingAt, 30f, 300f, Theme.Danger, 0.5f, 20f);
            _bursts.Fire(_landingAt, 20f, 180f, Theme.Ember, 0.4f, 12f);
            S.Feedback.Play(Sfx.Slam, 0.8f, 0.8f);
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
        }
    }
}
