using System.Collections.Generic;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Game.Audio;
using GaliosDen.Game.Gestures;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GaliosDen.Game.Challenges.Views
{
    /// <summary>
    /// Sigil: the enemy gathers a spell while the hero traces its glyph. The
    /// dots sit exactly where the rules judge them; the gold path joins the
    /// dots already reached and the teal ink follows the finger. The bar
    /// below runs out as the spell lands: finishing in its gold part (the
    /// first 60% of the time) reflects the spell, later only dispels it.
    /// </summary>
    public sealed class SigilView : ChallengeView
    {
        private const float BarWidth = 640f;
        private const float BarY = -540f;
        private const float OutroSeconds = 0.45f;

        private GlyphDrawer _glyph;

        /// <summary>The glyph on show (layout tests read its marks).</summary>
        public GlyphDrawer Glyph => _glyph;

        private Image _barBack;
        private Image _namePlate;
        private Image _reflectPlate;
        private Image _barFill;
        private Image _perfectMark;
        private TextMeshProUGUI _name;
        private TextMeshProUGUI _reflect;
        private Image _orb;
        private Image _orbCore;
        private ArcGraphic _orbRing;
        private RingBursts _bursts;

        private SigilAttack _sigil;
        private int _dots;
        private int _outcome;
        private float _outcomeAge;
        private Vector2 _orbFrom;
        private float _orbSize;

        public override InputKind Input => InputKind.Trace;

        public override bool SingleFinger => true;

        public override KeyboardStyle Keyboard => KeyboardStyle.Trace;

        public override IReadOnlyList<ActionPoint> KeyPath => _sigil?.Glyph.Dots;

        public override int KeyPathReached => _sigil != null ? _sigil.DotsReached : 0;

        public override bool TouchTrail => false;

        /// <summary>Above the glyph (its dots reach y = 0.4, 384 on the stage), never over a dot.</summary>
        public override Vector2? PillAnchor => new Vector2(0f, 600f);

        protected override float RetireSeconds => OutroSeconds;

        protected override void OnBuild()
        {
            _orbRing = Draw.Arc(Cues, "OrbRing", 90f, 8f, Color.white);
            _orbRing.Halo = 6f;
            _orbRing.Dashes = 7;
            _orbRing.DashFill = 0.55f;
            _orb = Draw.Image(Cues, "Orb", ChallengeSprites.SoftDot, Color.white, Vector2.zero, new Vector2(160f, 160f));
            _orbCore = Draw.Image(Cues, "OrbCore", ChallengeSprites.Dot, Color.white, Vector2.zero, new Vector2(60f, 60f));

            _barBack = Draw.Sliced(Back, "BarBack", ChallengeTheme.Obsidian, new Vector2(0f, BarY), new Vector2(BarWidth + 28f, 52f));
            _perfectMark = Draw.Image(Back, "PerfectMark", null, Color.white, Vector2.zero, new Vector2(8f, 74f));
            _namePlate = Draw.Sliced(Back, "NamePlate", ChallengeTheme.Plate, new Vector2(0f, BarY + 66f), new Vector2(200f, 60f));
            _reflectPlate = Draw.Sliced(Back, "ReflectPlate", ChallengeTheme.Plate, Vector2.zero, new Vector2(180f, 50f));
            _name = Draw.Display(S.Ui, Back, "Name", "", 34f, new Vector2(0f, BarY + 66f), new Vector2(BarWidth, 50f));
            _reflect = Draw.Text(S.Ui, Back, "Reflect", "REFLECT", 32f, Color.white, Vector2.zero, new Vector2(BarWidth, 40f), 0.2f);
            _barFill = Draw.Sliced(Cues, "BarFill", Color.white, new Vector2(-BarWidth * 0.5f, BarY), new Vector2(BarWidth, 30f));
            _barFill.rectTransform.pivot = new Vector2(0f, 0.5f);
            _barFill.rectTransform.anchoredPosition = new Vector2(-BarWidth * 0.5f, BarY);

            _glyph = new GlyphDrawer(S.Ui, Cues, "Glyph");
            _bursts = new RingBursts(Cues, "Burst", 4);
        }

        protected override void OnBind()
        {
            _sigil = (SigilAttack)Challenge;
            _dots = 0;
            _outcome = 0;
            _outcomeAge = 0f;
            _orbSize = 80f;
            _glyph.Show(_sigil.Glyph, _sigil.HitRadius, Theme, Sense);
            _name.text = _sigil.Glyph.Name.ToUpperInvariant();
            Draw.GoldFill(_name, Theme);
            _namePlate.rectTransform.sizeDelta = new Vector2(_name.GetPreferredValues().x + 60f, 60f);

            float perfectShare = (float)(1.0 - _sigil.PerfectBy / _sigil.TimeLimit);
            float markX = -BarWidth * 0.5f + BarWidth * perfectShare;
            _perfectMark.rectTransform.anchoredPosition = new Vector2(markX, BarY);
            _perfectMark.color = Theme.Gold;
            // REFLECT hangs under the gold part of the bar, from the mark to the full end.
            var reflectAt = new Vector2(markX + (BarWidth * 0.5f - markX) * 0.5f, BarY - 62f);
            _reflect.rectTransform.anchoredPosition = reflectAt;
            _reflectPlate.rectTransform.anchoredPosition = reflectAt;
            _reflectPlate.rectTransform.sizeDelta = new Vector2(_reflect.GetPreferredValues().x + 44f, 50f);
            Draw.Plain(_reflect, Theme.Gold);
            _barBack.color = ChallengeTheme.Obsidian;
            _bursts.Clear();
            Draw.Show(_orb, true);
            Draw.Show(_orbCore, true);
            Draw.Show(_orbRing, true);
        }

        protected override void OnTick(float dt)
        {
            _bursts.Tick(dt);
            if (_sigil == null) return;

            // The glyph and the ink.
            Vector2? finger = null;
            if (_sigil.IsTracing && _sigil.Finger.HasValue) finger = ActionSpace.ToStage(_sigil.Finger.Value);
            float glyphAlpha = _outcome == 0 ? 1f : Mathf.Clamp01(1f - _outcomeAge / OutroSeconds);
            _glyph.Tick(dt, _sigil.DotsReached, finger, glyphAlpha);
            TickDotSounds();

            // The time left.
            float left = _sigil.TimeLimit > 0 ? Mathf.Clamp01((float)(_sigil.TimeLeft / _sigil.TimeLimit)) : 0f;
            _barFill.rectTransform.sizeDelta = new Vector2(Mathf.Max(30f, BarWidth * left), 30f);
            float perfectShare = (float)(1.0 - _sigil.PerfectBy / _sigil.TimeLimit);
            _barFill.color = left >= perfectShare ? Theme.Gold : left > 0.2f ? Theme.Ivory : Theme.Danger;
            Draw.Show(_barFill, left > 0f);
            // Past the mark the spell can only be dispelled: REFLECT goes dim instead of going away.
            bool reflects = left >= perfectShare;
            _reflect.color = reflects ? Theme.Gold : ChallengeTheme.Fade(Theme.Ivory, 0.45f);

            TickOrb(dt);
            if (_outcome == 0) S.Feedback.EnemyWindup(Mathf.Clamp01((float)(_sigil.Elapsed / _sigil.TimeLimit)));
        }

        private void TickDotSounds()
        {
            int reached = _sigil.DotsReached;
            if (reached > _dots) S.Feedback.Note(Mathf.Min(reached, 7), 0.45f);
            else if (reached < _dots && _outcome == 0) S.Feedback.Play(Sfx.Click, 0.35f, 0.8f);
            _dots = reached;
        }

        /// <summary>The spell gathering at the enemy; after the verdict it is reflected, dispelled or lands.</summary>
        private void TickOrb(float dt)
        {
            var at = S.EnemyStage;
            float k = Mathf.Clamp01((float)(_sigil.Elapsed / _sigil.TimeLimit));
            if (_outcome == 0)
            {
                _orbSize = Mathf.Lerp(80f, 230f, k);
                float pulse = 1f + 0.06f * Mathf.Sin(Age * (6f + 10f * k));
                PlaceOrb(at, _orbSize * pulse, 1f);
                _orbRing.StartAngle = Age * 140f;
                return;
            }

            _outcomeAge += dt;
            float t = Mathf.Clamp01(_outcomeAge / OutroSeconds);
            switch (_outcome)
            {
                case 1: // Reflected: it swells and bursts on its caster.
                    PlaceOrb(at, _orbSize * (1f + 0.6f * t), 1f - t);
                    break;
                case 2: // Dispelled: it collapses.
                    PlaceOrb(at, _orbSize * (1f - t), 1f - t);
                    break;
                default: // It lands on the hero.
                    float f = Mathf.Clamp01(t * 2.2f);
                    PlaceOrb(Vector2.Lerp(_orbFrom, S.HeroStage, f * f), _orbSize * (1f - 0.4f * f), f < 1f ? 1f : 1f - (t - 0.45f) / 0.55f);
                    break;
            }
        }

        private void PlaceOrb(Vector2 at, float size, float alpha)
        {
            _orb.rectTransform.anchoredPosition = at;
            _orbCore.rectTransform.anchoredPosition = at;
            _orbRing.rectTransform.anchoredPosition = at;
            _orb.rectTransform.sizeDelta = new Vector2(size * 1.5f, size * 1.5f);
            _orbCore.rectTransform.sizeDelta = new Vector2(size * 0.42f, size * 0.42f);
            _orbRing.Radius = size * 0.5f;
            Draw.Alpha(_orb, Theme.Ember, 0.55f * alpha);
            Draw.Alpha(_orbCore, Theme.GoldPale, alpha);
            Draw.Alpha(_orbRing, Theme.Danger, 0.85f * alpha);
        }

        protected override void OnJudged(ChallengeVerdict verdict, int index)
        {
            _outcomeAge = 0f;
            _orbFrom = S.EnemyStage;
            if (verdict.Landed && verdict.Judgement == StrikeJudgement.Perfect)
            {
                _outcome = 1;
                _glyph.Complete(Theme.Gold);
                _bursts.Fire(S.EnemyStage, _orbSize * 0.4f, _orbSize * 1.4f, Theme.Gold, 0.45f, 16f);
                _bursts.Rays(S.EnemyStage, _orbSize * 0.7f, _orbSize * 1.7f, Theme.GoldPale, 14, 0.42f, 70f);
                S.Feedback.EnemyStrike(0.4f);
                S.Feedback.HeroCast();
            }
            else if (verdict.Landed)
            {
                _outcome = 2;
                _glyph.Complete(Theme.Teal);
                _bursts.Fire(S.EnemyStage, _orbSize * 0.6f, _orbSize * 0.1f, Theme.Teal, 0.35f, 10f);
                S.Feedback.HeroCast();
            }
            else
            {
                _outcome = 3;
                _bursts.Fire(S.HeroStage, 40f, 220f, Theme.Danger, 0.4f, 14f);
            }
        }

        public override bool Describe(ChallengeVerdict verdict, int index, out JudgementStyle style, out string main, out string sub)
        {
            if (verdict.Landed && verdict.Judgement == StrikeJudgement.Perfect)
            {
                style = JudgementStyle.Perfect;
                main = "PERFECT";
                sub = "REFLECTED";
            }
            else if (verdict.Landed)
            {
                style = JudgementStyle.Dodge;
                main = "DISPELLED";
                sub = null;
            }
            else
            {
                style = JudgementStyle.Miss;
                main = "TOO SLOW";
                sub = null;
            }

            return true;
        }

        protected override void OnUnbind()
        {
            _sigil = null;
            _glyph.Hide();
            _bursts.Clear();
        }
    }
}
