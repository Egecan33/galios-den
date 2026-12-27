using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Game.Audio;
using GaliosDen.Game.Gestures;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.Challenges.Views
{
    /// <summary>
    /// Volley: three lanes run down the corridor to the hero's row, outlined
    /// in teal while they are safe. A bolt on its way turns its lane into a
    /// striped red one, filled from the far end as the bolt comes: the fill
    /// reaches the row at the moment of the impact, where a reticle closes.
    /// The hero token sits in the lane the rules put the hero in (wherever
    /// the finger is across the screen), glides there, and grows spikes while
    /// its lane is under fire. The row is drawn above the potion and ability
    /// buttons; the rules only ask which lane the finger is in.
    /// </summary>
    public sealed class VolleyView : ChallengeView
    {
        private const int MaxBolts = 8;
        private const float RowY = -340f;
        private const float LaneBottom = RowY - 112f;
        private const float LaneTop = 326f;
        private const float FarScale = 0.36f;
        private const float AfterLanding = 0.18f;
        private const float TargetRadius = 64f;
        private const float TokenRadius = 84f;

        /// <summary>The landing marks lie on the floor: circles drawn flat.</summary>
        private const float Flat = 0.42f;

        private readonly LaneGraphic[] _lanes = new LaneGraphic[3];
        private readonly LaneGraphic[] _dangers = new LaneGraphic[3];
        private readonly int[] _next = new int[3];
        private readonly float[] _flash = new float[3];
        private readonly ArcGraphic[] _reticles = new ArcGraphic[MaxBolts];
        private readonly Image[] _bolts = new Image[MaxBolts];
        private readonly Image[] _boltEdges = new Image[MaxBolts];
        private readonly Image[] _glows = new Image[MaxBolts];
        private Image _tokenBack;
        private ArcGraphic _tokenRing;
        private Image _token;
        private RingBursts _bursts;
        private RingBursts _marks;

        private VolleyAttack _volley;
        private int _landed;
        private int _hits;
        private int _lane;
        private int _shownState = -1;
        private float _tokenX;
        private float _hurt = -1f;

        private static float LaneX(int lane) => (float)(Lanes.CenterOf(lane) * ActionSpace.HalfWidth);

        private static float LaneWidth => (float)(Lanes.CenterOffset * ActionSpace.HalfWidth);

        public override InputKind Input => InputKind.Drag;

        public override KeyboardStyle Keyboard => KeyboardStyle.Lanes;

        public override bool SingleFinger => true;

        /// <summary>Over the far end of the lanes, so no bolt starts behind the words.</summary>
        public override Vector2? PillAnchor => new Vector2(0f, 510f);

        public override Vector2 JudgeAnchor => new Vector2(_tokenX * 0.6f, RowY + 230f);

        protected override void OnBuild()
        {
            for (int i = 0; i < 3; i++) _lanes[i] = Lane(Back, "Lane" + i, i);
            for (int i = 0; i < 3; i++) _dangers[i] = Lane(Cues, "Danger" + i, i);
            for (int i = 0; i < MaxBolts; i++)
            {
                _reticles[i] = Draw.Arc(Cues, "Reticle" + i, 120f, 9f, Color.white);
                _reticles[i].Spikes = 4;
                _reticles[i].SpikeLength = 22f;
                _reticles[i].Halo = 5f;
            }

            _bursts = new RingBursts(Cues, "Burst", 6);
            var floor = Draw.Group(Cues, "Floor");
            floor.localScale = new Vector3(1f, Flat, 1f);
            _marks = new RingBursts(floor, "Mark", 4);

            _tokenBack = Draw.Image(Cues, "TokenBack", ChallengeSprites.Dot, Color.white, Vector2.zero, new Vector2(TokenRadius * 2f, TokenRadius * 2f));
            _tokenRing = Draw.Arc(Cues, "TokenRing", TokenRadius, 8f, Color.white);
            _tokenRing.SpikeLength = 18f;
            _tokenRing.Halo = 6f;
            _token = Draw.Image(Cues, "Token", ChallengeSprites.Shield, Color.white, Vector2.zero, new Vector2(104f, 104f));

            // One kind after the other, so each kind is one batch.
            for (int i = 0; i < MaxBolts; i++) _glows[i] = Draw.Image(Cues, "Glow" + i, ChallengeSprites.SoftDot, Color.white, Vector2.zero, new Vector2(120f, 230f));
            for (int i = 0; i < MaxBolts; i++) _boltEdges[i] = Bolt(Cues, "BoltEdge" + i, 1.16f);
            for (int i = 0; i < MaxBolts; i++) _bolts[i] = Bolt(Cues, "Bolt" + i, 1f);
        }

        private static LaneGraphic Lane(Transform parent, string name, int index)
        {
            var rt = Draw.Group(parent, name);
            rt.gameObject.AddComponent<CanvasRenderer>();
            var lane = rt.gameObject.AddComponent<LaneGraphic>();
            lane.raycastTarget = false;
            float x = LaneX(index - 1);
            float half = LaneWidth * 0.5f - 11f;
            lane.Shape(new Vector2(x, LaneBottom), half, new Vector2(x * FarScale, LaneTop), half * FarScale);
            return lane;
        }

        private Image Bolt(Transform parent, string name, float size)
        {
            var bolt = Draw.Image(parent, name, ChallengeSprites.Arrow, Color.white, Vector2.zero, new Vector2(100f, 146f) * size);
            bolt.rectTransform.localEulerAngles = new Vector3(0f, 0f, 180f);
            return bolt;
        }

        protected override void OnBind()
        {
            _volley = (VolleyAttack)Challenge;
            _landed = 0;
            _hits = 0;
            _lane = _volley.HeroLane;
            _tokenX = LaneX(_lane);
            _hurt = -1f;
            _shownState = -1;
            _bursts.Clear();
            _marks.Clear();
            for (int i = 0; i < 3; i++)
            {
                _next[i] = -1;
                _flash[i] = 0f;
                Draw.Show(_dangers[i], false);
            }

            for (int i = 0; i < MaxBolts; i++)
            {
                Draw.Show(_reticles[i], false);
                ShowBolt(i, false);
            }

            DrawSafeLanes();
        }

        private void ShowBolt(int i, bool visible)
        {
            Draw.Show(_bolts[i], visible);
            Draw.Show(_boltEdges[i], visible);
            Draw.Show(_glows[i], visible);
        }

        protected override void OnTick(float dt)
        {
            _bursts.Tick(dt);
            _marks.Tick(dt);
            if (_volley == null) return;
            double now = _volley.Elapsed;
            TickLandings();
            TickBolts(now);
            TickDangers(now, dt);
            DrawSafeLanes();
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
                var at = new Vector2(LaneX(bolt.Lane), RowY);
                var mark = new Vector2(at.x, (RowY - 30f) / Flat);
                bool hit = _volley.Hits > _hits && bolt.Lane == _volley.HeroLane;
                _flash[bolt.Lane + 1] = 1f;
                if (hit)
                {
                    _hits++;
                    _hurt = 0f;
                    _bursts.Fire(at, 60f, 190f, Theme.Danger, 0.32f, 14f);
                    _marks.Fire(mark, 60f, 210f, Theme.Danger, 0.36f, 18f);
                    S.Overlay.Flash(Theme.Danger, 0.35f, 0.2f);
                    S.Feedback.Play(Sfx.Hit, 0.55f, 0.9f);
                }
                else
                {
                    _marks.Fire(mark, 40f, 170f, Theme.Ember, 0.3f, 14f);
                    S.Feedback.Play(Sfx.Whiff, 0.25f, 1.2f);
                }

                _landed++;
            }

            _hits = _volley.Hits;
        }

        /// <summary>Where a bolt is on its lane: it gathers speed, and the lane's fill comes down with it.</summary>
        private static float BoltY(float k) => Mathf.Lerp(LaneTop - 24f, RowY, k * (0.5f + 0.5f * k));

        private float Progress(int bolt, double now) => Mathf.Clamp01((float)((now - _volley.Bolts[bolt].MarkerAt) / _volley.MarkerLead));

        private void TickBolts(double now)
        {
            var bolts = _volley.Bolts;
            int count = Mathf.Min(MaxBolts, bolts.Count);
            for (int i = 0; i < 3; i++) _next[i] = -1;
            for (int i = 0; i < count; i++)
            {
                var bolt = bolts[i];
                bool live = now >= bolt.MarkerAt && now < bolt.LandsAt + AfterLanding && !(_volley.IsDone && now >= bolt.LandsAt);
                bool flying = live && now < bolt.LandsAt;
                Draw.Show(_reticles[i], live);
                ShowBolt(i, flying);
                if (!live) continue;

                float k = Progress(i, now);
                float seen = Sense.CueAlpha(k);
                float fade = flying ? 1f : 1f - (float)((now - bolt.LandsAt) / AfterLanding);
                var reticle = _reticles[i];
                reticle.rectTransform.anchoredPosition = new Vector2(LaneX(bolt.Lane), RowY);
                reticle.Radius = Mathf.Lerp(150f, TargetRadius, k);
                reticle.Thickness = Mathf.Lerp(7f, 12f, k);
                reticle.StartAngle = 45f + 90f * k;
                Draw.Alpha(reticle, Theme.Danger, (0.45f + 0.55f * k) * seen * fade);

                if (!flying) continue;
                int lane = bolt.Lane + 1;
                if (_next[lane] < 0) _next[lane] = i;
                float y = BoltY(k);
                float scale = Mathf.Lerp(0.55f, 1f, 1f - _dangers[lane].Along(y));
                var at = new Vector2(_dangers[lane].XAt(y), y);
                var size = new Vector3(scale, scale, 1f);
                _bolts[i].rectTransform.anchoredPosition = at;
                _bolts[i].rectTransform.localScale = size;
                _boltEdges[i].rectTransform.anchoredPosition = at;
                _boltEdges[i].rectTransform.localScale = size;
                _glows[i].rectTransform.anchoredPosition = at + new Vector2(0f, 56f * scale);
                _glows[i].rectTransform.localScale = size;
                Draw.Alpha(_bolts[i], Color.Lerp(Theme.Ember, Theme.GoldPale, 0.18f + 0.12f * Mathf.Sin(Age * 24f)), seen);
                Draw.Alpha(_boltEdges[i], ChallengeTheme.Obsidian, seen);
                Draw.Alpha(_glows[i], Theme.Ember, 0.55f * seen);
            }
        }

        /// <summary>The lanes under fire: stripes running at the hero, the fill as far down as the next bolt, and a short flash as one lands.</summary>
        private void TickDangers(double now, float dt)
        {
            float scroll = Sense.ReducedMotion ? 0f : Age * 130f;
            for (int i = 0; i < 3; i++)
            {
                _flash[i] = Mathf.Max(0f, _flash[i] - dt / AfterLanding);
                int next = _next[i];
                bool shown = next >= 0 || _flash[i] > 0f;
                Draw.Show(_dangers[i], shown);
                if (!shown) continue;
                var lane = _dangers[i];
                float flash = _flash[i] * _flash[i];
                if (next < 0)
                {
                    lane.color = ChallengeTheme.Fade(Color.Lerp(Theme.Danger, Theme.Ivory, 0.45f), 0.55f * flash);
                    lane.Edge(ChallengeTheme.Fade(Theme.Danger, _flash[i]), 9f);
                    lane.Danger(0f, scroll, 1f, Color.clear);
                    continue;
                }

                float k = Progress(next, now);
                float seen = Sense.CueAlpha(k) * Mathf.Clamp01(k * 9f);
                lane.color = ChallengeTheme.Fade(Color.Lerp(Theme.Danger, Theme.Ivory, 0.4f * flash), (0.14f + 0.08f * k) * seen + 0.35f * flash);
                lane.Edge(ChallengeTheme.Fade(Theme.Danger, seen), 9f);
                lane.Danger(0.34f + 0.14f * k, scroll, lane.Along(BoltY(k)), ChallengeTheme.Fade(Theme.Danger, 0.42f * seen));
            }
        }

        /// <summary>The safe lanes, redrawn only when a lane changes or the hero steps.</summary>
        private void DrawSafeLanes()
        {
            int state = _lane + 1;
            for (int i = 0; i < 3; i++) state = state * 2 + (_next[i] >= 0 ? 1 : 0);
            if (state == _shownState) return;
            _shownState = state;
            for (int i = 0; i < 3; i++)
            {
                bool danger = _next[i] >= 0;
                bool here = i == _lane + 1;
                _lanes[i].color = here && !danger ? ChallengeTheme.Fade(Theme.Teal, 0.2f) : new Color(0.07f, 0.045f, 0.1f, 0.34f);
                _lanes[i].Edge(ChallengeTheme.Fade(Theme.Teal, danger ? 0f : here ? 1f : 0.6f), here ? 9f : 6f);
            }
        }

        private void TickToken(float dt)
        {
            float target = LaneX(_volley.HeroLane);
            float gap = target - _tokenX;
            _tokenX = Mathf.Lerp(_tokenX, target, 1f - Mathf.Exp(-dt * 22f));
            var at = new Vector2(_tokenX, RowY);
            _token.rectTransform.anchoredPosition = at;
            _tokenBack.rectTransform.anchoredPosition = at;
            _tokenRing.rectTransform.anchoredPosition = at;

            // Under fire the ring turns red and spiked: get out.
            bool fire = _next[_lane + 1] >= 0 && !_volley.IsDone;
            Color tint = Theme.Teal;
            Color ring = fire ? Theme.Danger : Theme.Teal;
            float scale = fire && !Sense.ReducedMotion ? 1f + 0.05f * Mathf.Sin(Age * 22f) : 1f;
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
            // The shield leans into the step.
            _token.rectTransform.localEulerAngles = new Vector3(0f, 0f, Sense.ReducedMotion ? 0f : Mathf.Clamp(-gap * 0.08f, -18f, 18f));
            _tokenBack.color = ChallengeTheme.Obsidian;
            _tokenRing.Spikes = fire ? 10 : 0;
            _tokenRing.color = ring;
        }

        protected override void OnJudged(ChallengeVerdict verdict, int index)
        {
            var at = new Vector2(_tokenX, RowY);
            if (verdict.Judgement == StrikeJudgement.Perfect)
            {
                _bursts.Fire(at, TokenRadius, 210f, Theme.Gold, 0.45f, 16f);
                _bursts.Rays(at, 110f, 220f, Theme.GoldPale, 12, 0.4f, 56f);
            }
            else if (verdict.Landed)
            {
                _bursts.Fire(at, TokenRadius, 170f, Theme.Teal, 0.35f, 10f);
            }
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
            _marks.Clear();
        }
    }
}
