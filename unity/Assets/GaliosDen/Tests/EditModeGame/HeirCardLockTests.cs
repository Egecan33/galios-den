using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Game.UI;
using NUnit.Framework;

namespace GaliosDen.Game.EditTests
{
    /// <summary>
    /// The heir card marks a class the house has not bought: only someone who
    /// married in can carry one, and the blood never does.
    /// </summary>
    public sealed class HeirCardLockTests
    {
        [Test]
        public void The_card_locks_a_spouse_trade_the_house_has_not_bought_and_never_the_blood()
        {
            int locked = 0, open = 0;
            for (int seed = 1; seed <= 40; seed++)
            {
                var family = Progression.NewGame(new SeededRandom((ulong)seed));
                var house = family.Bloodline;
                house.EndRun(new HeirEnding(HeirFate.Escaped, 5, null, 100, 100));
                house.PassYears(new SeededRandom((ulong)seed + 1), null, house.Current, 18);
                family.Record(new RunResult(RunOutcome.Escaped, 20000, 0, 2, 2, 0, 0));
                foreach (var adult in house.Living.Where(p => house.CheckMatch(p) == MatchCheck.Ok).ToList())
                    family.ArrangeMatch(adult, 0);

                foreach (var person in house.Living)
                {
                    bool mark = HeirCard.ClassLocked(person, family);
                    if (person.IsBlood) Assert.That(mark, Is.False, $"{person.Name} is of the blood");
                    Assert.That(mark, Is.EqualTo(!family.Manor.IsUnlocked(person.Class)));
                    if (mark) locked++;
                    else if (!person.IsBlood) open++;
                }

                Assert.That(HeirCard.ClassLocked(house.Living.First(), null), Is.False, "no family, no mark");
            }

            Assert.That(locked, Is.GreaterThan(0), "a spouse with an unbought class was seen");
            Assert.That(open, Is.GreaterThan(0), "a spouse whose class the house owns is not marked");
        }
    }
}
