using GaliosDen.Core.Combat;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>Perfects in a row: what adds to the row, what ends it, and the steps the fight shows.</summary>
    public sealed class PerfectRowTests
    {
        [Test]
        public void Only_a_Perfect_adds_to_the_row_and_anything_else_ends_it()
        {
            Assert.That(PerfectRow.After(0, StrikeJudgement.Perfect), Is.EqualTo(1));
            Assert.That(PerfectRow.After(9, StrikeJudgement.Perfect), Is.EqualTo(10));
            Assert.That(PerfectRow.After(9, StrikeJudgement.Good), Is.EqualTo(0));
            Assert.That(PerfectRow.After(9, StrikeJudgement.Late), Is.EqualTo(0));
        }

        [TestCase(0, 0)]
        [TestCase(2, 0)]
        [TestCase(3, 1)]
        [TestCase(5, 1)]
        [TestCase(6, 2)]
        [TestCase(9, 2)]
        [TestCase(10, 3)]
        [TestCase(200, 3)]
        public void The_row_grows_a_step_at_three_six_and_ten(int row, int step)
        {
            Assert.That(PerfectRow.StepOf(row), Is.EqualTo(step));
        }

        [Test]
        public void Only_every_third_Perfect_of_a_row_sings()
        {
            var sung = new System.Collections.Generic.List<int>();
            for (int row = 0; row <= 10; row++) if (PerfectRow.Sings(row)) sung.Add(row);
            Assert.That(sung, Is.EqualTo(new[] { 3, 6, 9 }));
        }
    }
}
