using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using NUnit.Framework;

namespace GaliosDen.Core.Tests.Patterns
{
    /// <summary>
    /// The challenges have skill in them: the Human pilot answers most but not
    /// all of them, and the Novice clearly fewer. Measured over the first four
    /// biomes (depths 1 to 12). "Answered" is not being hit for an enemy
    /// attack, landing for a beat of the hero's turn, and landing the finisher
    /// for a stagger.
    /// </summary>
    public sealed class PatternStatisticsTests
    {
        private const int Seeds = 400;

        /// <summary>DESIGN brief: a Human answers each challenge about 70 to 97% of the time.</summary>
        private const double HumanFloor = 0.70;

        private const double HumanCeiling = 0.97;

        /// <summary>"Clearly less": at least this many points under the Human.</summary>
        private const double NoviceGap = 0.05;

        private static IEnumerable<object> AllCases => ChallengeCase.All.Cast<object>();

        [TestCaseSource(nameof(AllCases))]
        public void Human_answers_most_but_not_all_and_the_novice_clearly_fewer(object boxed)
        {
            var @case = (ChallengeCase)boxed;
            var human = Measure(@case, PilotSkill.Human);
            var novice = Measure(@case, PilotSkill.Novice);
            TestContext.WriteLine($"RATE {@case.Name,-18} human {human.Answered:P1}  novice {novice.Answered:P1}  human parry {human.Parried:P1}");

            Assert.That(human.Answered, Is.InRange(HumanFloor, HumanCeiling));
            Assert.That(novice.Answered, Is.LessThanOrEqualTo(human.Answered - NoviceGap));
        }

        [Test]
        public void Parrying_a_strike_is_the_rewarding_answer_and_dodging_the_safe_one()
        {
            var parrying = Measure(Strike, PilotSkill.Human.Preferring(DefenseKind.Parry));
            var dodging = Measure(Strike, PilotSkill.Human.Preferring(DefenseKind.Dodge));
            TestContext.WriteLine($"RATE Strike parry-first: parried {parrying.Parried:P1}; dodge-first: dodged {dodging.Dodged:P1}");

            Assert.That(parrying.Parried, Is.InRange(0.75, 0.90));
            Assert.That(dodging.Dodged, Is.InRange(0.90, 0.97));
        }

        private static ChallengeCase Strike => ChallengeCase.Patterns.First(c => c.Name == nameof(PatternId.Strike));

        private static Rates Measure(ChallengeCase @case, PilotSkill skill)
        {
            int units = 0;
            int answered = 0;
            int verdicts = 0;
            int parried = 0;
            int dodged = 0;
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var challenge = @case.Create(Contexts.AtDepth(Contexts.DepthForSeed(seed)), (ulong)seed);
                ChallengeRunner.Play(challenge, skill, (ulong)(seed + 10_000));
                foreach (bool success in @case.Successes(challenge))
                {
                    units++;
                    if (success) answered++;
                }

                verdicts += challenge.Verdicts.Count;
                parried += challenge.Verdicts.Count(v => v.Defense == DefenseKind.Parry);
                dodged += challenge.Verdicts.Count(v => v.Defense == DefenseKind.Dodge);
            }

            return new Rates(answered / (double)units, parried / (double)verdicts, dodged / (double)verdicts);
        }

        private readonly struct Rates
        {
            public Rates(double answered, double parried, double dodged)
            {
                Answered = answered;
                Parried = parried;
                Dodged = dodged;
            }

            public double Answered { get; }

            public double Parried { get; }

            public double Dodged { get; }
        }
    }
}
