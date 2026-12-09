using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Simulation;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>
    /// A class bought in the Barracks reaches the family: a cousin trained
    /// in it comes home at once, and children keep being born to it. A class
    /// still locked is never born into the blood.
    /// </summary>
    public sealed class UnlockedClassTests
    {
        private const int Seeds = 200;

        private static RunReport Run(RunOutcome outcome, int gold) =>
            new RunReport { Mode = GameModeId.Bloodline, Outcome = outcome, Floor = 5, GoldCarried = gold };

        /// <summary>A new house played for <paramref name="descents"/> descents by the bot, then rich enough for any class.</summary>
        private static Progression PlayedHouse(int seed, int descents)
        {
            var family = Progression.NewGame(new SeededRandom((ulong)seed));
            for (int i = 0; i < descents; i++)
            {
                if (family.NeedsHeir) FamilyBot.SendStrongest(family);
                family.Record(Run(i % 3 == 2 ? RunOutcome.Fallen : RunOutcome.Escaped, 400));
            }

            if (family.NeedsHeir) FamilyBot.SendStrongest(family);
            family.Record(Run(RunOutcome.Escaped, 5000));
            return family;
        }

        private static bool InTheBlood(Progression family, HeroClassId heroClass) =>
            family.Bloodline.All.Any(p => p.IsBlood && p.Class == heroClass);

        [Test]
        public void A_class_bought_in_the_Barracks_is_offered_at_the_very_next_heir_choice()
        {
            int offered = 0;
            for (int seed = 1; seed <= Seeds; seed++)
            {
                var family = PlayedHouse(seed, 1 + seed % 6);
                Assert.That(InTheBlood(family, HeroClassId.Duelist), Is.False, "a locked class is never born");
                Assert.That(family.TryUnlock(HeroClassId.Duelist), Is.True);
                if (family.Candidates.Any(p => p.Class == HeroClassId.Duelist)) offered++;
            }

            Assert.That(offered, Is.EqualTo(Seeds), $"only {offered} of {Seeds} houses could send a Duelist down right after buying it");
        }

        [Test]
        public void The_cousin_who_brings_the_class_is_of_the_blood_named_in_the_chronicle_and_seen_in_the_codex()
        {
            var family = PlayedHouse(7, 3);
            int before = family.Bloodline.All.Count;
            Assert.That(family.TryUnlock(HeroClassId.Bard, out var cousin), Is.True);

            Assert.That(cousin, Is.Not.Null);
            Assert.That(family.Bloodline.All.Count, Is.EqualTo(before + 1), "one cousin, nobody else");
            Assert.That(cousin.Class, Is.EqualTo(HeroClassId.Bard));
            Assert.That(cousin.Kin, Is.EqualTo(Kin.Cadet));
            Assert.That(family.Bloodline.CheckSend(cousin), Is.EqualTo(SendCheck.Ok), "of age and playable at once");
            Assert.That(family.Bloodline.AgeOf(cousin), Is.EqualTo(FamilyTuning.CadetAge));
            var line = family.ChronicleKept.Last();
            Assert.That(line.PersonId, Is.EqualTo(cousin.Id));
            Assert.That(line.Text, Does.Contain(cousin.Name).And.Contain("Bard"));
            foreach (var gene in cousin.Genes) Assert.That(family.Codex.FirstSeenBy(gene), Is.Not.Null);

            // Buying a class the blood already carries brings no one.
            var knightHouse = PlayedHouse(8, 2);
            Assert.That(knightHouse.Bloodline.WelcomeClass(HeroClassId.Knight), Is.Null, "the founder is a Knight");
            Assert.That(family.Bloodline.WelcomeClass(HeroClassId.Bard), Is.Null, "the Bard cousin came once");
        }

        [Test]
        public void After_an_unlock_the_new_class_keeps_being_born()
        {
            int born = 0, ofNewClass = 0;
            for (int seed = 1; seed <= 60; seed++)
            {
                var family = PlayedHouse(seed, 2);
                family.TryUnlock(HeroClassId.Alchemist);
                int firstNew = family.Bloodline.NextId;
                for (int i = 0; i < 12; i++)
                {
                    if (family.NeedsHeir) FamilyBot.SendStrongest(family);
                    FamilyBot.ArrangeMatches(family);
                    family.Record(Run(i % 3 == 2 ? RunOutcome.Fallen : RunOutcome.Escaped, 400));
                }

                foreach (var child in family.Bloodline.All.Where(p => p.Id >= firstNew && p.Kin == Kin.Blood))
                {
                    born++;
                    if (child.Class == HeroClassId.Alchemist) ofNewClass++;
                }
            }

            Assert.That(born, Is.GreaterThan(100));
            int percent = ofNewClass * 100 / born;
            Assert.That(percent, Is.InRange(25, 80),$"{ofNewClass} of {born} children were Alchemists (Knight and Alchemist open)");
        }

        [Test]
        public void A_locked_class_is_never_born_into_the_blood()
        {
            var locked = new[] { HeroClassId.Brute, HeroClassId.Alchemist, HeroClassId.Bard };
            for (int seed = 1; seed <= 60; seed++)
            {
                var family = PlayedHouse(seed, 1);
                family.TryUnlock(HeroClassId.Duelist);
                for (int i = 0; i < 15; i++)
                {
                    if (family.NeedsHeir) FamilyBot.SendStrongest(family);
                    FamilyBot.ArrangeMatches(family);
                    family.Record(Run(i % 3 == 2 ? RunOutcome.Fallen : RunOutcome.Escaped, 400));
                }

                var wrong = family.Bloodline.All.FirstOrDefault(p => p.IsBlood && locked.Contains(p.Class));
                Assert.That(wrong, Is.Null, $"seed {seed}: {wrong?.Name} is a {wrong?.Class}, still locked");
            }
        }

        [Test]
        public void A_save_with_an_unlocked_class_the_family_never_saw_gets_its_cousin_once()
        {
            // A save from before this fix: Duelist bought, no Duelist anywhere in the blood.
            var family = PlayedHouse(11, 3);
            var save = family.ToSaveData();
            save.manor.unlockedClasses = new List<string>(save.manor.unlockedClasses) { "Duelist" };
            int people = save.bloodline.heirs.Count;

            var loaded = new Progression(save);
            Assert.That(loaded.Candidates.Count(p => p.Class == HeroClassId.Duelist), Is.EqualTo(1));
            Assert.That(loaded.Bloodline.All.Count, Is.EqualTo(people + 1));

            var again = new Progression(loaded.ToSaveData());
            Assert.That(again.Bloodline.All.Count, Is.EqualTo(people + 1), "loading again brings no second cousin");
            Assert.That(again.Bloodline.All.Count(p => p.IsBlood && p.Class == HeroClassId.Duelist), Is.EqualTo(1));
        }
    }
}
