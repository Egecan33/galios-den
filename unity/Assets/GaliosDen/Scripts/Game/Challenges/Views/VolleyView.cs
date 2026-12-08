using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Game.Audio;
using GaliosDen.Game.Gestures;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.Challenges.Views
{
    /// <summary>
    /// Volley: three lanes run down to the hero's row. Each bolt is
    /// telegraphed by a striped red lane and a reticle closing on the row
    /// where it will land; the bolt itself drops down the lane and lands as
    /// the reticle closes. The hero token sits in the lane the rules put the
    /// hero in (wherever the finger is across the screen) and glides there.
    /// </summary>
    public sealed class VolleyView : ChallengeView
    {
        private const int MaxBolts = 8;
        private const float TopY = 360f;
        private const float LaneTop = 430f;
        private const float AfterLanding = 0.18f;

        private readonly Image[] _lanes = new Image[3];
        private readonly Image[] _dividers = new Image[2];
        private readonly Image[] _markers = new Image[MaxBolts];
        private readonly ArcGraphic[] _reticles = new ArcGraphic[MaxBolts];
        private readonly Image[] _bolts = new Image[MaxBolts];
        private readonly Image[] _glows = new Image[MaxBolts];
        private Image _heroLane;
        private Image _tokenBack;
        private Image _token;
        private RingBursts _bursts;

        private VolleyAttack _volley;
        private int _landed;
        private int _hits;
        private int _lane;
        private float _tokenX;
        private float _hurt = -1f;

        private static float HeroY => (float)(Lanes.HeroY * ActionSpace.HalfHeight);

        private static float LaneX(int lane) => (float)(Lanes.CenterOf(lane) * ActionSpace.HalfWidth);

        private static float LaneWidth => (float)(Lanes.CenterOffset * ActionSpace.HalfWidth);

        public override InputKind Input => InputKind.Drag;

        public override KeyboardStyle Keyboard => KeyboardStyle.Lanes;

        public override bool SingleFinger => true;

        public override Vector2 JudgeAnchor => new Vector2(_tokenX, HeroY + 230f);

        protected override void OnBuild()
        {
            float bottom = HeroY - 95f;
            float laneLength = LaneTop - bottom;
            float midY = (LaneTop + bottom) * 0.5f;
            for (int i = 0; i < 3; i++)
                _lanes[i] = Draw.Image(Back, "Lane" + i, null, Color.white, new Vector2(LaneX(i - 1), midY), new Vector2(LaneWidth - 14f, laneLength));
            for (int i = 0; i < 2; i++)
                _dividers[i] = Draw.Image(Back, "Divider" + i, null, Color.white, new Vector2((i == 0 ? -1f : 1f) * (float)(Lanes.Threshold * ActionSpace.HalfWidth), midY), new Vector2(5f, laneLength));

            _heroLane = Draw.Image(Cues, "HeroLane", ChallengeSprites.Gradient, Color.white, Vector2.zero, new Vector2(LaneWidth - 14f, 300f));
            for (int i = 0; i < MaxBolts; i++)
            {
                _markers[i] = Draw.Image(Cues, "Marker" + i, ChallengeSprites.Stripes, Color.white, new Vector2(0f, midY), new Vector2(LaneWidth - 30f, laneLength));
                _markers[i].type = Image.Type.Tiled;
                _reticles[i] = Draw.Arc(Cues, "Reticle" + i, 120f, 9f, Color.white);
                _reticles[i].Spikes = 4;
                _reticles[i].SpikeLength = 22f;
            }

            for (int i = 0; i < MaxBolts; i++)
            {
                _glows[i] = Draw.Image(Cues, "Glow" + i, ChallengeSprites.SoftDot, Color.white, Vector2.zero, new Vector2(110f, 200f));
                _bolts[i] = Draw.Image(Cues, "Bolt" + i, ChallengeSprites.Arrow, Color.white, Vector2.zero, new Vector2(78f, 118f));
                _bolts[i].rectTransform.localEulerAngles = new Vector3(0f, 0f, 180f);
            }

            _tokenBack = Draw.Image(Cues, "TokenBack", ChallengeSprites.Dot, Color.white, Vector2.zero, new Vector2(170f, 170f));
            _token = Draw.Image(Cues, "Token", ChallengeSprites.Shield, Color.white, Vector2.zero, new Vector2(118f, 118f));
            _bursts = new RingBursts(Cues, "Burst", 6);
        }

        protected override void OnBind()
        {
            _volley = (VolleyAttack)Challenge;
            _landed = 0;
            _hits = 0;
            _lane = _volley.HeroLane;
            _tokenX = LaneX(_lane);
            _hurt = -1f;
            _bursts.Clear();
            for (int i = 0; i < 3; i++) _lanes[i].color = new Color(0.07f, 0.045f, 0.1f, 0.32f);
            for (int i = 0; i < 2; i++) _dividers[i].color = ChallengeTheme.Fade(Theme.Ivory, 0.28f);
            for (int i = 0; i < MaxBolts; i++)
            {
                Draw.Show(_markers[i], false);
                Draw.Show(_reticles[i], false);
                Draw.Show(_bolts[i], false);
                Draw.Show(_glows[i], false);
            }
        }

        protected override void OnTick(float dt)
        {
            _bursts.Tick(dt);
            if (_volley == null) return;
            double now = _volley.Elapsed;
            TickLandings();
            TickBolts(now);
            TickToken(dt);
            S.Feedback.EnemyWindup(_volley.IsDone ? 0f : 0.35f + 0.1f * Mathf.Sin(Age * 7f));
        }

        private void TickLandings()
        {
            if (_volley.HeroLane != _lane)
            {
                _lane = _volley.HeroLane;
                if (!_volley.IsDone) S.Feedback.Play(Sfx.Swing, 0.2f, 1.5f);
            }

            while (_landed < _volley.Landed)
            {
                var bolt = _volley.Bolts[_landed];
                var at = new Vector2(LaneX(bolt.Lane), HeroY);
                bool hit = _volley.Hits > _hits && bolt.Lane == _volley.HeroLane;
                if (hit)
                {
                    _hits++;
                    _hurt = 0f;
                    _bursts.Fire(at, 40f, 190f, Theme.Danger, 0.35f, 14f);
                    S.Overlay.Flash(Theme.Danger, 0.35f, 0.2f);
                    S.Feedback.Play(Sfx.Hit, 0.55f, 0.9f);
                }
                else
                {
                    _bursts.Fire(at, 30f, 120f, ChallengeTheme.Fade(Theme.Ivory, 0.6f), 0.25f, 8f);
                    S.Feedback.Play(Sfx.Whiff, 0.25f, 1.2f);
                }

                _landed++;
            }

            _hits = _volley.Hits;
        }

        private void TickBolts(double now)
        {
            var bolts = _volley.Bolts;
            int count = Mathf.Min(MaxBolts, bolts.Count);
            double lead = _volley.MarkerLead;
            for (int i = 0; i < count; i++)
            {
                var bolt = bolts[i];
                bool live = now >= bolt.MarkerAt && now < bolt.LandsAt + AfterLanding && !(_volley.IsDone && now >= bolt.LandsAt);
                Draw.Show(_markers[i], live);
                Draw.Show(_reticles[i], live);
                bool flying = live && now < bolt.LandsAt;
                Draw.Show(_bolts[i], flying);
                Draw.Show(_glows[i], flying);
                if (!live) continue;

                float k = Mathf.Clamp01((float)((now - bolt.MarkerAt) / lead));
                float seen = Sense.CueAlpha(k);
                float fade = now < bolt.LandsAt ? 1f : 1f - (float)((now - bolt.LandsAt) / AfterLanding);
                float x = LaneX(bolt.Lane);

                var marker = _markers[i];
                marker.rectTransform.anchoredPosition = new Vector2(x, marker.rectTransform.anchoredPosition.y);
                Draw.Alpha(marker, Theme.Danger, (0.18f + 0.32f * k) * seen * fade);

                var reticle = _reticles[i];
                reticle.rectTransform.anchoredPosition = new Vector2(x, HeroY);
                reticle.Radius = Mathf.Lerp(150f, 62f, k);
                reticle.StartAngle = 45f + 90f * k;
                Draw.Alpha(reticle, Theme.Danger, (0.5f + 0.5f * k) * seen * fade);

                if (!flying) continue;
                float y = Mathf.Lerp(TopY, HeroY, k * k);
                _bolts[i].rectTransform.anchoredPosition = new Vector2(x, y);
                _glows[i].rectTransform.anchoredPosition = new Vector2(x, y + 50f);
                Draw.Alpha(_bolts[i], Theme.Ember, seen);
                Draw.Alpha(_glows[i], Theme.Danger, 0.45f * seen);
            }
        }

        private void TickToken(float dt)
        {
            float target = LaneX(_volley.HeroLane);
            _tokenX = Mathf.Lerp(_tokenX, target, 1f - Mathf.Exp(-dt * 22f));
            var at = new Vector2(_tokenX, HeroY);
            _token.rectTransform.anchoredPosition = at;
            _tokenBack.rectTransform.anchoredPosition = at;
            _heroLane.rectTransform.anchoredPosition = new Vector2(target, HeroY + 80f);
            Draw.Alpha(_heroLane, Theme.Teal, 0.16f);

            Color tint = Theme.Teal;
            float scale = 1f;
            if (_hurt >= 0f)
            {
                _hurt += dt;
                float k = Mathf.Clamp01(_hurt / 0.3f);
                tint = Color.Lerp(Theme.Danger, Theme.Teal, k);
                scale = 1f + 0.25f * (1f - k);
                if (k >= 1f) _hurt = -1f;
            }

            _token.color = tint;
            _token.rectTransform.localScale = new Vector3(scale, scale, 1f);
            _tokenBack.color = ChallengeTheme.Obsidian;
        }

        protected override void OnJudged(ChallengeVerdict verdict, int index)
        {
            var at = new Vector2(_tokenX, HeroY);
            if (verdict.Judgement == StrikeJudgement.Perfect) _bursts.Fire(at, 60f, 210f, Theme.Gold, 0.45f, 14f);
            else if (verdict.Landed) _bursts.Fire(at, 60f, 170f, Theme.Teal, 0.35f, 10f);
        }

        public override bool Describe(ChallengeVerdict verdict, int index, out JudgementStyle style, out string main, out string sub)
        {
            if (verdict.Judgement == StrikeJudgement.Perfect)
            {
                style = JudgementStyle.Perfect;
                main = "PERFECT";
                sub = "UNTOUCHED";
            }
            else if (verdict.Landed)
            {
                style = JudgementStyle.Dodge;
                main = "DODGE";
                sub = "GRAZED";
            }
            else
            {
                style = JudgementStyle.Miss;
                main = "HIT";
                sub = verdict.Hits > 1 ? HitWords(verdict.Hits) : null;
            }

            return true;
        }

        private static string HitWords(int hits)
        {
            switch (hits)
            {
                case 2: return "TWICE";
                case 3: return "3 BOLTS";
                case 4: return "4 BOLTS";
                case 5: return "5 BOLTS";
                case 6: return "6 BOLTS";
                case 7: return "7 BOLTS";
                default: return "8 BOLTS";
            }
        }

        protected override void OnUnbind()
        {
            _volley = null;
            _bursts.Clear();
        }
    }
}
