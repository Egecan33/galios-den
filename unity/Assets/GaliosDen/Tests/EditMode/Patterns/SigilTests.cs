using System;
using System.Linq;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Randomness;
using NUnit.Framework;

namespace GaliosDen.Core.Tests.Patterns
{
    /// <summary>The glyph catalog, the tracer the Sigil and the Rune Door share, and the Sigil itself.</summary>
    public sealed class SigilTests
    {
        private const double Radius = 0.17;

        private static Glyph Line => Glyphs.All.Single(g => g.Name == "Line");

        private static SigilAttack Sigil(TimingProfile timing = null, ulong seed = 1) =>
            (SigilAttack)PatternFactory.Create(PatternId.Sigil, Contexts.Basic(timing), new SeededRandom(seed));

        /// <summary>Draws the whole glyph from <paramref name="at"/> at <paramref name="pace"/> units per second, then lifts.</summary>
        private static void TraceGlyph(SigilAttack sigil, double at, double pace = 2)
        {
            var dots = sigil.Glyph.Dots;
            ChallengeRunner.At(sigil, at, PlayerAction.Press(dots[0].X, dots[0].Y));
            double time = at;
            for (int i = 1; i < dots.Count && !sigil.IsDone; i++)
            {
                time += dots[i - 1].DistanceTo(dots[i]) / pace;
                ChallengeRunner.At(sigil, time, PlayerAction.Move(dots[i].X, dots[i].Y));
            }

            ChallengeRunner.At(sigil, time + 0.04, PlayerAction.Release(dots[dots.Count - 1].X, dots[dots.Count - 1].Y));
        }

        // The catalog

        [Test]
        public void The_catalog_has_at_least_seven_distinct_glyphs_inside_the_thumb_zone()
        {
            Assert.That(Glyphs.All.Count, Is.GreaterThanOrEqualTo(7));
            Assert.That(Glyphs.All.Select(g => g.Name).Distinct().Count(), Is.EqualTo(Glyphs.All.Count));
            foreach (var glyph in Glyphs.All)
            {
                Assert.That(glyph.Difficulty, Is.InRange(1, Glyphs.MaxDifficulty), glyph.Name);
                Assert.That(glyph.Dots.All(d => Math.Abs(d.X) <= Glyphs.MaxX + 1e-9 && Math.Abs(d.Y) <= Glyphs.MaxY + 1e-9), glyph.Name);
                for (int i = 1; i < glyph.Dots.Count; i++)
                {
                    Assert.That(glyph.Dots[i - 1].DistanceTo(glyph.Dots[i]), Is.GreaterThan(Radius * 1.5), $"{glyph.Name} dot {i}");
                }
            }

            for (int difficulty = 1; difficulty <= Glyphs.MaxDifficulty; difficulty++)
            {
                Assert.That(Glyphs.All.Count(g => g.Difficulty == difficulty), Is.GreaterThanOrEqualTo(2), $"difficulty {difficulty}");
            }
        }

        [TestCase(1, 1)]
        [TestCase(4, 1)]
        [TestCase(5, 2)]
        [TestCase(9, 3)]
        [TestCase(40, 3)]
        public void Glyphs_get_harder_with_depth(int depth, int top)
        {
            Assert.That(Glyphs.DifficultyFor(depth), Is.EqualTo(top));
            for (ulong seed = 1; seed <= 50; seed++)
            {
                Assert.That(Glyphs.Pick(new SeededRandom(seed), depth).Difficulty, Is.InRange(top - 1, top));
            }
        }

        [TestCase(1)]
        [TestCase(12)]
        public void Pick_distinct_never_repeats_a_glyph(int depth)
        {
            for (ulong seed = 1; seed <= 50; seed++)
            {
                var picked = Glyphs.PickDistinct(new SeededRandom(seed), depth, 3);
                Assert.That(picked.Count, Is.EqualTo(3));
                Assert.That(picked.Distinct().Count(), Is.EqualTo(3));
            }
        }

        // The tracer

        [Test]
        public void The_tracer_starts_only_on_the_first_dot()
        {
            var tracer = new GlyphTracer(Line, Radius);
            tracer.Press(0.5, 0);
            Assert.That(tracer.IsTracing, Is.False);
            Assert.That(tracer.Finger, Is.Null);
            tracer.Press(-0.5, 0.1);
            Assert.That(tracer.IsTracing, Is.True);
            Assert.That(tracer.DotsReached, Is.EqualTo(1));
        }

        [Test]
        public void One_move_through_every_dot_completes_the_glyph()
        {
            var tracer = new GlyphTracer(Line, Radius);
            tracer.Press(-0.5, 0);
            tracer.Move(0.5, 0.05);
            Assert.That(tracer.IsComplete, Is.True);
            tracer.Release();
            Assert.That(tracer.IsComplete, Is.True, "a finished glyph stays finished");
        }

        [Test]
        public void Dots_count_only_in_order()
        {
            var zigzag = Glyphs.All.Single(g => g.Name == "Zigzag");
            var tracer = new GlyphTracer(zigzag, Radius);
            tracer.Press(zigzag.Dots[0].X, zigzag.Dots[0].Y);
            // Straight to the third dot along y = 0.2, missing the second (y = -0.2).
            tracer.Move(zigzag.Dots[2].X, zigzag.Dots[2].Y);
            Assert.That(tracer.DotsReached, Is.EqualTo(1));
            tracer.Move(zigzag.Dots[1].X, zigzag.Dots[1].Y);
            Assert.That(tracer.DotsReached, Is.EqualTo(2));
        }

        [Test]
        public void Lifting_before_the_end_restarts_the_glyph()
        {
            var tracer = new GlyphTracer(Line, Radius);
            tracer.Press(-0.5, 0);
            tracer.Move(0, 0);
            Assert.That(tracer.DotsReached, Is.EqualTo(2));
            tracer.Release();
            Assert.That(tracer.DotsReached, Is.Zero);
            tracer.Press(0, 0);
            tracer.Move(0.5, 0);
            Assert.That(tracer.IsComplete, Is.False, "picking up where the finger left off does not count");
        }

        [Test]
        public void A_wider_radius_forgives_a_looser_line()
        {
            var tight = new GlyphTracer(Line, Radius);
            var loose = new GlyphTracer(Line, Radius * 1.5);
            foreach (var tracer in new[] { tight, loose })
            {
                tracer.Press(-0.5, 0);
                tracer.Move(0.5, 0.2);
            }

            Assert.That(tight.IsComplete, Is.False);
            Assert.That(loose.IsComplete, Is.True);
        }

        // The Sigil

        [Test]
        public void A_glyph_drawn_quickly_reflects_the_spell()
        {
            var sigil = Sigil();
            TraceGlyph(sigil, 0.2);
            var verdict = sigil.Verdicts.Single();
            Assert.That(sigil.Elapsed, Is.LessThanOrEqualTo(sigil.PerfectBy));
            Assert.That(verdict.Judgement, Is.EqualTo(StrikeJudgement.Perfect));
            Assert.That(verdict.Defense, Is.EqualTo(DefenseKind.Parry));
        }

        [Test]
        public void A_glyph_drawn_late_but_in_time_dispels_it()
        {
            var sigil = Sigil();
            double pace = sigil.Glyph.PathLength / (sigil.TimeLimit - sigil.PerfectBy) * 1.5;
            TraceGlyph(sigil, sigil.PerfectBy, pace);
            var verdict = sigil.Verdicts.Single();
            Assert.That(verdict.Judgement, Is.EqualTo(StrikeJudgement.Good));
            Assert.That(verdict.Defense, Is.EqualTo(DefenseKind.Dodge));
        }

        [Test]
        public void Lifting_mid_glyph_and_never_finishing_lets_the_spell_land()
        {
            var sigil = Sigil();
            var dots = sigil.Glyph.Dots;
            ChallengeRunner.At(sigil, 0.2, PlayerAction.Press(dots[0].X, dots[0].Y));
            ChallengeRunner.At(sigil, 0.5, PlayerAction.Move(dots[1].X, dots[1].Y));
            ChallengeRunner.At(sigil, 0.55, PlayerAction.Release(dots[1].X, dots[1].Y));
            ChallengeRunner.At(sigil, 0.6, PlayerAction.Press(dots[1].X, dots[1].Y));
            for (int i = 2; i < dots.Count; i++) ChallengeRunner.At(sigil, 0.6 + 0.1 * i, PlayerAction.Move(dots[i].X, dots[i].Y));
            Assert.That(sigil.IsDone, Is.False);
            var verdict = ChallengeRunner.Finish(sigil).Single();
            Assert.That(verdict.Judgement, Is.EqualTo(StrikeJudgement.Late));
            Assert.That(verdict.IncomingScale, Is.EqualTo(1.2));
        }

        [Test]
        public void Short_glyphs_are_quick_spells_and_none_lasts_over_two_point_eight_seconds()
        {
            foreach (int depth in new[] { 1, 5, 9 })
            {
                for (ulong seed = 1; seed <= 30; seed++)
                {
                    var sigil = (SigilAttack)PatternFactory.Create(PatternId.Sigil, Contexts.AtDepth(depth), new SeededRandom(seed));
                    double cast = Math.Min(2.8, 1.0 + 0.8 * sigil.Glyph.PathLength);
                    Assert.That(sigil.TimeLimit, Is.EqualTo(cast / Contexts.Speed(depth)).Within(1e-9), sigil.Glyph.Name);
                }
            }
        }

        [Test]
        public void Trace_radius_and_extra_time_come_from_the_profile()
        {
            var normal = Sigil();
            var steady = Sigil(Contexts.Profile(t => t.TraceRadiusScale = 1.5));
            var bookworm = Sigil(Contexts.Profile(t => t.ExtraTimeScale = 1.4));
            Assert.That(normal.HitRadius, Is.EqualTo(Radius).Within(1e-9));
            Assert.That(steady.HitRadius, Is.EqualTo(Radius * 1.5).Within(1e-9));
            Assert.That(bookworm.Glyph.Name, Is.EqualTo(normal.Glyph.Name));
            Assert.That(bookworm.TimeLimit, Is.EqualTo(normal.TimeLimit * 1.4).Within(1e-9));
            Assert.That(bookworm.PerfectBy, Is.EqualTo(normal.PerfectBy * 1.4).Within(1e-9));
        }

        [Test]
        public void A_pilots_slip_costs_a_whole_retrace()
        {
            // Over many seeds some Novice plans slip; each slip lifts mid-glyph and starts over from the first dot.
            int slips = 0;
            for (ulong seed = 1; seed <= 200; seed++)
            {
                var sigil = Sigil(seed: seed);
                var plan = sigil.PlanSolution(PilotSkill.Novice, new SeededRandom(seed));
                var first = sigil.Glyph.Dots[0];
                int startsOnFirstDot = plan.Count(a => a.Action.Kind == ActionKind.Press && a.Action.X == first.X && a.Action.Y == first.Y);
                int presses = plan.Count(a => a.Action.Kind == ActionKind.Press);
                if (presses == 1) continue;
                slips++;
                Assert.That(startsOnFirstDot, Is.EqualTo(2), $"seed {seed}");
                Assert.That(presses, Is.EqualTo(3), $"seed {seed}: down, back down mid-stroke, then the fresh start");
            }

            Assert.That(slips, Is.InRange(10, 60));
        }
    }
}
