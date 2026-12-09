using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Game.Audio;
using GaliosDen.Game.Gestures;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.Challenges.Views
{
    /// <summary>
    /// Strike, Heavy Slam, Feint, Shadow Strike and Twin Strike: a ring
    /// closes onto the enemy. Time maps to radius, so the answer windows are
    /// drawn as bands the ring passes through: gold for a Perfect parry,
    /// ivory for a Good one, teal for the wider dodge. A Heavy Slam is red and
    /// spiked with no parry band (it cannot be blocked). A Feint's first ring
    /// shatters at 55% and a quick real one follows. A Shadow ring fades
    /// halfway and the darbuka keeps the beat (tek, tek, tek, dum on the
    /// impact) while the music steps back; each stroke ripples out of the
    /// target only for a player who cannot hear it (see <see cref="RipplesShow"/>). Twin rings are drawn doubled,
    /// with two marks that fill as each is answered. A Paranoid heir's decoy
    /// closes too fast and pops on the target.
    /// </summary>
    public sealed class RingStrikeView : ChallengeView
    {
        private const float BaseRadius = 118f;
        private const float StartScale = 3f;
        private const float RingThickness = 13f;

        private RectTransform _backRoot;
        private RectTransform _cueRoot;
        private Image _shade;
        private ArcGraphic _dodgeBand;
        private ArcGraphic _goodBand;
        private ArcGraphic _perfectBand;
        private ArcGraphic _target;
        private ArcGraphic _closing;
        private ArcGraphic _under;
        private ArcGraphic _double;
        private ArcGraphic _decoy;
        private ArcGraphic _shatter;
        private readonly Image[] _pips = new Image[4];
        private readonly Image[] _marks = new Image[2];
        private Image _pipPlate;
        private Image _markPlate;
        private RingBursts _bursts;

        private RingStrike _ring;
        private float _r0;
        private float _rs;
        private int _ringIndex;
        private int _beat;
        private bool _pinged;
        private bool _pressed;
        private float _shatterAge = -1f;
        private float _shatterRadius;
        private float _decoyPop = -1f;
        private int _answered;

        public override InputKind Input => PatternCatalog.Info(_ring.Pattern).Input;

        public override Vector2 JudgeAnchor => S.EnemyStage + new Vector2(0f, _r0 + 120f);

        public override Vector2? PillAnchor => S.EnemyStage + new Vector2(0f, _r0 * StartScale * 0.55f + 150f);

        public override bool HeavyHit(ChallengeVerdict verdict) => _ring != null && _ring.Heavy;

        /// <summary>A Shadow's hidden ring is kept by the drum (and its ripples).</summary>
        public override bool SoundCues => _ring != null && _ring.HidesAfter.HasValue;

        public override bool Listening => SoundCues && !_ring.IsDone;

        /// <summary>
        /// A Shadow Strike is a game for the ear: its beat ripples show only for a player who cannot hear the drum
        /// (the game muted or at zero volume, or a Tone-Deaf heir) or who asked for them ("Visual sound cues" in
        /// Settings). Read on every beat, so muting or unmuting mid-ring takes effect at once.
        /// </summary>
        public bool RipplesShow
        {
            get
            {
                var sound = Context?.Sound;
                return Sense.ToneDeaf || sound == null || sound.Inaudible || sound.VisualCues;
            }
        }

        /// <summary>Beat ripples drawn since the view was built (tests).</summary>
        public int Ripples { get; private set; }

        protected override void OnBuild()
        {
            _backRoot = Draw.Group(Back, "Ring");
            _cueRoot = Draw.Group(Cues, "Ring");
            _shade = Draw.Image(_backRoot, "Shade", ChallengeSprites.SoftDot, new Color(0f, 0f, 0f, 0.38f), Vector2.zero, new Vector2(300f, 300f));
            _dodgeBand = Draw.Arc(_backRoot, "DodgeBand", BaseRadius, 40f, Color.white);
            _goodBand = Draw.Arc(_backRoot, "GoodBand", BaseRadius, 30f, Color.white);
            _perfectBand = Draw.Arc(_backRoot, "PerfectBand", BaseRadius, 16f, Color.white);
            _target = Draw.Arc(_backRoot, "Target", BaseRadius, 4f, Color.white);
            _pipPlate = Draw.Sliced(_backRoot, "PipPlate", ChallengeTheme.Obsidian, Vector2.zero, new Vector2(4 * 40f + 26f, 48f));
            _markPlate = Draw.Sliced(_backRoot, "MarkPlate", ChallengeTheme.Obsidian, Vector2.zero, new Vector2(2 * 46f + 30f, 50f));
            for (int i = 0; i < _pips.Length; i++)
                _pips[i] = Draw.Image(_backRoot, "Pip" + i, ChallengeSprites.Dot, Color.white, Vector2.zero, new Vector2(28f, 28f));
            for (int i = 0; i < _marks.Length; i++)
                _marks[i] = Draw.Image(_backRoot, "Mark" + i, ChallengeSprites.Diamond, Color.white, Vector2.zero, new Vector2(30f, 30f));

            _decoy = Draw.Arc(_cueRoot, "Decoy", BaseRadius, RingThickness, Color.white);
            _under = Draw.Arc(_cueRoot, "Under", BaseRadius, RingThickness + 10f, Color.black);
            _closing = Draw.Arc(_cueRoot, "Closing", BaseRadius, RingThickness, Color.white);
            _double = Draw.Arc(_cueRoot, "Double", BaseRadius, 5f, Color.white);
            _shatter = Draw.Arc(_cueRoot, "Shatter", BaseRadius, RingThickness, Color.white);
            _bursts = new RingBursts(_cueRoot, "Burst", 7);
        }

        protected override void OnBind()
        {
            _ring = (RingStrike)Challenge;
            float scale = Context.Enemy != null ? Mathf.Clamp(Context.Enemy.RingScale, 0.7f, 1.4f) : 1f;
            _r0 = BaseRadius * scale;
            _rs = _r0 * StartScale;
            _ringIndex = -1;
            _answered = 0;
            _pressed = false;
            _shatterAge = -1f;
            _decoyPop = -1f;
            _shatter.gameObject.SetActive(false);
            _bursts.Clear();

            _shade.rectTransform.sizeDelta = Vector2.one * (_r0 * 2.6f);
            _target.Radius = _r0;

            bool twin = _ring.StrikeCount > 1;
            for (int i = 0; i < _marks.Length; i++)
            {
                Draw.Show(_marks[i], twin);
                _marks[i].rectTransform.anchoredPosition = new Vector2((i - 0.5f) * 46f, -_r0 - 50f);
                _marks[i].color = ChallengeTheme.Fade(Theme.Ivory, 0.35f);
                _marks[i].rectTransform.localScale = Vector3.one;
            }

            for (int i = 0; i < _pips.Length; i++)
            {
                Draw.Show(_pips[i], Sense.BeatPips);
                _pips[i].rectTransform.anchoredPosition = new Vector2((i - 1.5f) * 40f, -_r0 - (twin ? 106f : 50f));
            }

            Draw.Show(_markPlate, twin);
            _markPlate.rectTransform.anchoredPosition = new Vector2(0f, -_r0 - 50f);
            Draw.Show(_pipPlate, Sense.BeatPips);
            _pipPlate.rectTransform.anchoredPosition = new Vector2(0f, -_r0 - (twin ? 106f : 50f));

            StyleClosing(_closing);
            StyleClosing(_under);
            _under.Thickness = RingThickness + 10f;
            _under.SpikeLength = 26f;
            StyleClosing(_decoy);
            Draw.Show(_decoy, false);
            Draw.Show(_double, twin);
            Place();
            StartRing(_ring.RingIndex);
        }

        private void StyleClosing(ArcGraphic arc)
        {
            arc.Thickness = RingThickness;
            arc.Spikes = _ring.Heavy ? 18 : 0;
            arc.SpikeLength = 20f;
            arc.Dashes = 0;
            arc.InnerAlpha = 1f;
        }

        private Color ClosingColor(bool fake)
        {
            if (_ring.Heavy) return Theme.Danger;
            if (fake && Sense.FeintTell) return Theme.Feint;
            if (Sense.GhostTouched) return Color.Lerp(Theme.Ivory, Theme.Teal, 0.35f);
            return Theme.Ivory;
        }

        private void StartRing(int index)
        {
            if (_ringIndex == 0 && _ring.Pattern == PatternId.Feint && index == 1) Shatter();
            _ringIndex = index;
            _beat = 0;
            _pinged = false;
            _pressed = false;

            // Time maps to radius; the windows become bands the ring passes through.
            var parry = _ring.ParryWindows;
            var dodge = _ring.DodgeWindows;
            Band(_dodgeBand, dodge.GoodEarly, dodge.GoodLate);
            Band(_goodBand, parry.GoodEarly, parry.GoodLate);
            Band(_perfectBand, parry.PerfectEarly, parry.PerfectLate);
            _dodgeBand.color = ChallengeTheme.Fade(Theme.Teal, 0.2f);
            _dodgeBand.InnerAlpha = 0.6f;
            bool parryable = _ring.CanParry;
            Draw.Show(_goodBand, parryable);
            Draw.Show(_perfectBand, parryable);
            _goodBand.color = ChallengeTheme.Fade(Theme.Ivory, 0.2f);
            _perfectBand.color = ChallengeTheme.Fade(Theme.Gold, Sense.EagleEye ? 0.8f : 0.5f);
            if (Sense.EagleEye) _perfectBand.Thickness += 2f;

            bool fake = _ring.IsFakeRing;
            _closing.color = ClosingColor(fake);
            _closing.Dashes = fake && Sense.FeintTell ? 14 : 0;
            _under.Dashes = _closing.Dashes;
            _double.color = ChallengeTheme.Fade(_closing.color, 0.6f);
            Draw.Show(_double, _ring.StrikeCount > 1 && index == 0);
            if (_ring.Heavy && index == 0) S.Feedback.Play(Sfx.Roar, 0.35f, 1.1f);
        }

        private void Band(ArcGraphic band, double early, double late)
        {
            float outer = RadiusAt(-early);
            float inner = Mathf.Max(_r0 * 0.25f, RadiusAt(late));
            band.SetBand(inner, outer);
        }

        /// <summary>The closing ring's radius <paramref name="delta"/> seconds after the impact.</summary>
        private float RadiusAt(double delta) => _r0 - (_rs - _r0) * (float)(delta / _ring.RingWindup);

        private void Shatter()
        {
            _shatterAge = 0f;
            _shatterRadius = _closing.Radius;
            _shatter.Radius = _shatterRadius;
            _shatter.Dashes = 12;
            _shatter.DashFill = 0.45f;
            _shatter.Spikes = 0;
            _shatter.color = Theme.Feint;
            _shatter.gameObject.SetActive(true);
            S.Feedback.Play(Sfx.Feint, 0.6f);
            S.Popups.Show(JudgementStyle.Info, "FEINT", null, S.EnemyStage + new Vector2(0f, _shatterRadius + 50f), 0.75f);
        }

        private void Place()
        {
            var at = S.EnemyStage;
            if ((_backRoot.anchoredPosition - at).sqrMagnitude > 0.25f) _backRoot.anchoredPosition = at;
            _cueRoot.anchoredPosition = at;
        }

        protected override void OnTick(float dt)
        {
            _bursts.Tick(dt);
            TickShatter(dt);
            if (_ring == null || Challenge == null) return;
            Place();
            if (_ring.RingIndex != _ringIndex) StartRing(_ring.RingIndex);

            double now = _ring.Elapsed;
            bool between = _ring.IsBetweenRings || _ring.IsDone;
            float p = (float)_ring.RingProgress;
            double delta = now - _ring.ImpactTime;

            // The closing ring.
            float radius = Mathf.Max(_r0 * 0.3f, _r0 + (_rs - _r0) * (1f - p));
            _closing.Radius = radius;
            _under.Radius = radius;
            _double.Radius = radius - 15f;
            float alpha = between ? 0f : Mathf.Clamp01(p * 8f) * Sense.CueAlpha(p);
            if (_ring.HidesAfter.HasValue)
            {
                double fadeFrom = _ring.HidesAfter.Value;
                alpha *= Mathf.Clamp01(1f - (float)((now - fadeFrom) / (0.1 * _ring.RingWindup)));
            }

            if (delta > 0) alpha *= Mathf.Clamp01(1f - (float)(delta / _ring.LateLimit) * 0.6f);
            SetAlpha(_closing, ClosingColor(_ring.IsFakeRing), alpha);
            SetAlpha(_under, new Color(0.04f, 0.02f, 0.06f, 0.5f), alpha);
            SetAlpha(_double, ClosingColor(_ring.IsFakeRing), alpha * 0.6f);

            // The target lights inside the windows, unless the ring is hidden: no glow may give a Shadow's beat away.
            bool hidden = _ring.IsRingHidden;
            bool inPerfect = !between && !hidden && !_ring.IsFakeRing && _ring.CanParry
                && delta >= -_ring.ParryWindows.PerfectEarly && delta <= _ring.ParryWindows.PerfectLate;
            bool inGood = !between && !hidden && !_ring.IsFakeRing
                && delta >= -(_ring.CanParry ? _ring.ParryWindows.GoodEarly : _ring.DodgeWindows.GoodEarly)
                && delta <= (_ring.CanParry ? _ring.ParryWindows.GoodLate : _ring.DodgeWindows.GoodLate);
            Color target = inPerfect ? Theme.Gold : inGood ? Theme.Ivory : ChallengeTheme.Fade(Theme.Ivory, 0.55f);
            _target.color = target;
            _target.Thickness = _pressed ? 9f : inPerfect ? 7f : 4f;
            _shade.color = new Color(0f, 0f, 0f, inGood ? 0.5f : 0.38f);

            // Eagle Eye: a ping a beat before the moment.
            if (Sense.EagleEye && !_pinged && !between && !_ring.IsFakeRing && delta >= -0.14)
            {
                _pinged = true;
                _bursts.Fire(Vector2.zero, _r0 * 0.7f, _r0 * 1.15f, ChallengeTheme.Fade(Theme.Gold, 0.8f), 0.2f, 5f);
            }

            TickBeats(now, between);
            TickDecoy(now, dt);

            if (!between && !_ring.IsFakeRing) S.Feedback.EnemyWindup(Mathf.Clamp01(p));
            else if (_ring.IsFakeRing) S.Feedback.EnemyWindup(Mathf.Clamp01(p) * 0.8f);
        }

        /// <summary>The darbuka under a hidden ring (and pips for those who see the beat): tek, tek, tek, DUM on the impact.</summary>
        private void TickBeats(double now, bool between)
        {
            double unit = _ring.RingWindup / 4.0;
            int beat = between || _ring.IsFakeRing ? 0 : Mathf.Clamp((int)((now - _ring.RingStartedAt) / unit), 0, 4);
            while (_beat < beat)
            {
                _beat++;
                if (!_ring.HidesAfter.HasValue) continue;
                // Each stroke and its twin: a ripple out of the target, ivory on the teks and gold on the
                // impact's dum, so a Shadow reads with the sound off (or under a Tone-Deaf heir's silence).
                bool dum = _beat == 4;
                S.Feedback.Drum(dum, dum ? CueLevels.ShadowDum : CueLevels.ShadowTek);
                if (!RipplesShow) continue;
                _bursts.Fire(Vector2.zero, _r0 * 0.55f, _r0 * (dum ? 1.1f : 0.95f), dum ? Theme.Gold : Theme.Ivory, dum ? 0.3f : 0.26f, dum ? 11f : 8f);
                Ripples++;
                Pulse(dum ? 1 : 0);
            }

            if (!Sense.BeatPips) return;
            for (int i = 0; i < _pips.Length; i++)
            {
                bool lit = !between && _beat > i;
                Color c = i == 3 ? Theme.Gold : Theme.Ivory;
                _pips[i].color = lit ? c : ChallengeTheme.Fade(c, 0.25f);
                float s = lit && _beat == i + 1 ? 1.25f : 1f;
                _pips[i].rectTransform.localScale = new Vector3(s, s, 1f);
            }
        }

        private void TickDecoy(double now, float dt)
        {
            if (!_ring.HasDecoy)
            {
                Draw.Show(_decoy, false);
                return;
            }

            double appears = _ring.DecoyAppearsAt.GetValueOrDefault();
            double impact = _ring.DecoyImpactTime.GetValueOrDefault();
            if (now < appears || _decoyPop >= 0.25f || _ring.IsDone)
            {
                Draw.Show(_decoy, false);
                return;
            }

            Draw.Show(_decoy, true);
            if (now >= impact)
            {
                if (_decoyPop < 0f)
                {
                    _decoyPop = 0f;
                    _bursts.Fire(Vector2.zero, _r0, _r0 * 1.3f, ChallengeTheme.Fade(Theme.Ivory, 0.5f), 0.2f, 5f);
                }

                _decoyPop += dt;
                SetAlpha(_decoy, ClosingColor(false), Mathf.Clamp01(1f - _decoyPop / 0.25f) * 0.8f);
                return;
            }

            float k = (float)((now - appears) / (impact - appears));
            _decoy.Radius = _r0 + (_rs - _r0) * (1f - k);
            SetAlpha(_decoy, ClosingColor(false), Mathf.Clamp01(k * 8f) * Sense.CueAlpha(k));
        }

        private void TickShatter(float dt)
        {
            if (_shatterAge < 0f) return;
            _shatterAge += dt;
            float k = _shatterAge / 0.3f;
            if (k >= 1f)
            {
                _shatterAge = -1f;
                _shatter.gameObject.SetActive(false);
                return;
            }

            _shatter.Radius = _shatterRadius + 50f * Draw.EaseOutCubic(k);
            _shatter.DashFill = Mathf.Lerp(0.45f, 0.1f, k);
            SetAlpha(_shatter, Theme.Feint, 1f - k);
        }

        private static void SetAlpha(ArcGraphic arc, Color color, float alpha)
        {
            color.a *= alpha;
            arc.color = color;
        }

        protected override void OnGesture(in GestureEvent e)
        {
            if (_ring == null) return;
            if (e.Action.Kind == ActionKind.Press) _pressed = true;
            else if (e.Action.Kind == ActionKind.Release || e.Action.Kind == ActionKind.Swipe) _pressed = false;
        }

        protected override void OnJudged(ChallengeVerdict verdict, int index)
        {
            Color c;
            float grow;
            if (!verdict.Landed)
            {
                c = Theme.Danger;
                grow = 0.75f;
            }
            else if (verdict.Judgement == StrikeJudgement.Perfect)
            {
                c = Theme.Gold;
                grow = 1.8f;
            }
            else
            {
                c = verdict.Defense == DefenseKind.Dodge ? Theme.Teal : Theme.Ivory;
                grow = 1.45f;
            }

            _bursts.Fire(Vector2.zero, _r0, _r0 * grow, c, verdict.Judgement == StrikeJudgement.Perfect ? 0.45f : 0.32f,
                verdict.Judgement == StrikeJudgement.Perfect ? 16f : 9f);
            if (verdict.Judgement == StrikeJudgement.Perfect && verdict.Landed)
                _bursts.Fire(Vector2.zero, _r0 * 0.6f, _r0 * 1.3f, Theme.GoldPale, 0.3f, 6f);

            if (_answered < _marks.Length)
            {
                _marks[_answered].color = c;
                _marks[_answered].rectTransform.localScale = Vector3.one * 1.25f;
            }

            _answered++;
            _pressed = false;
        }

        protected override void OnUnbind()
        {
            _ring = null;
            _bursts.Clear();
            _shatterAge = -1f;
            _shatter.gameObject.SetActive(false);
        }
    }
}
