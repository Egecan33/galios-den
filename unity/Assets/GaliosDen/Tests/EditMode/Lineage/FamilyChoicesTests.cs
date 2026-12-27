using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Randomness;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>
    /// Family choices (unity/DESIGN.md, "Family choices"): a match within the
    /// house against new blood, measured over many houses; who trains whom, to
    /// the end or cut short; the marks deaths leave; saves.
    /// </summary>
    public sealed class FamilyChoicesTests
    {
        private static readonly HeroClassId[] AllClasses = { HeroClassId.Knight, HeroClassId.Duelist, HeroClassId.Brute, HeroClassId.Alchemist, HeroClassId.Bard };

        /// <summary>A new family whose founder came home once, then <paramref name="years"/> on.</summary>
        private static Progression Grown(int seed, int years)
        {
            var family = Progression.NewGame(new SeededRandom((ulong)seed));
            var house = family.Bloodline;
            house.EndRun(new HeirEnding(HeirFate.Escaped, 5, null, 100, 100));
            house.PassYears(new SeededRandom((ulong)seed + 1), null, house.Current, years);
            return family;
        }

        [Test]
        public void A_match_within_the_house_concentrates_the_blood_and_an_outsider_brings_new_blood()
        {
            const int houses = 300, children = 12;
            double outTrue = 0, outFlaws = 0, outNew = 0, homeTrue = 0, homeFlaws = 0, homeNew = 0;
            int outKids = 0, homeKids = 0, measured = 0;
            for (int seed = 1; seed <= houses; seed++)
            {
                var family = Grown(seed, 18);
                var house = family.Bloodline;
                var adult = house.Living.FirstOrDefault(p => house.CheckMatch(p) == MatchCheck.Ok && p.Genes.Count > 0);
                if (adult == null) continue;
                measured++;
                var suitors = house.SuitorsFor(adult);
                Assert.That(suitors.Count(s => s.Match == MatchKind.House), Is.EqualTo(FamilyTuning.HouseSuitors));
                for (int s = 0; s < suitors.Count; s++)
                {
                    bool home = suitors[s].Match == MatchKind.House;
                    var random = new SeededRandom((ulong)(seed * 97 + s));
                    for (int k = 0; k < children; k++)
                    {
                        var child = FamilyBreeding.Child(adult, suitors[s], 100000 + k, house.Year, AllClasses, random, null);
                        int trueBred = child.TrueBred.Count;
                        int flaws = child.TrueBred.Count(g => GeneCatalog.Get(g).Kind == GeneKind.Burden);
                        int fresh = child.FromOtherParent.Count(g => !adult.Genes.Contains(g));
                        if (home)
                        {
                            homeTrue += trueBred;
                            homeFlaws += flaws;
                            homeNew += fresh;
                            homeKids++;
                        }
                        else
                        {
                            outTrue += trueBred;
                            outFlaws += flaws;
                            outNew += fresh;
                            outKids++;
                        }
                    }
                }
            }

            TestContext.WriteLine($"{measured} houses, {homeKids} children of a house match, {outKids} of an outsider match, per child:");
            TestContext.WriteLine($"  true-bred genes: house {homeTrue / homeKids:0.000}, outsider {outTrue / outKids:0.000}");
            TestContext.WriteLine($"  doubled flaws:   house {homeFlaws / homeKids:0.000}, outsider {outFlaws / outKids:0.000}");
            TestContext.WriteLine($"  new genes from the spouse: house {homeNew / homeKids:0.000}, outsider {outNew / outKids:0.000}");
            Assert.That(measured, Is.GreaterThan(houses / 3), "enough houses have an unwed adult with genes");
            Assert.That(homeTrue / homeKids, Is.GreaterThan(3 * outTrue / outKids), "a house match runs true far more often");
            Assert.That(homeFlaws / homeKids, Is.GreaterThan(2 * outFlaws / outKids), "and doubles hidden flaws more often");
            Assert.That(outNew / outKids, Is.GreaterThan(2 * homeNew / homeKids), "an outsider brings new genes");
        }

        [Test]
        public void A_house_match_is_recorded_on_both_and_the_bot_keeps_to_outsiders()
        {
            for (int seed = 1; seed < 60; seed++)
            {
                var family = Grown(seed, 18);
                var house = family.Bloodline;
                var adult = house.Living.FirstOrDefault(p => house.CheckMatch(p) == MatchCheck.Ok);
                if (adult == null) continue;
                var suitors = house.SuitorsFor(adult);
                int index = suitors.Count - 1;
                Assert.That(suitors[index].Match, Is.EqualTo(MatchKind.House));
                Assert.That(house.All.Any(p => p.Name == suitors[index].Name && p.IsAlive), Is.False, "never someone already in the tree");
                family.Record(new GaliosDen.Core.Runs.RunResult(GaliosDen.Core.Runs.RunOutcome.Escaped, 5000, 0, 2, 2, 0, 0));
                var spouse = family.ArrangeMatch(adult, index);
                Assert.That(spouse, Is.Not.Null);
                Assert.That(spouse.Kin, Is.EqualTo(Kin.MarriedIn), "a cousin who marries in never goes down");
                Assert.That(adult.Match, Is.EqualTo(MatchKind.House));
                Assert.That(spouse.Match, Is.EqualTo(MatchKind.House));
                Assert.That(adult.WedYear, Is.EqualTo(house.Year));
                Assert.That(spouse.House, Is.EqualTo(house.FamilyName));
                return;
            }

            Assert.Fail("no unwed adult in 60 houses");
        }

        [TestCase(MatchKind.Outsider, "new blood")]
        [TestCase(MatchKind.House, "cousin")]
        public void An_arranged_match_writes_one_wedding_line_that_names_its_kind(MatchKind kind, string named)
        {
            for (int seed = 1; seed < 60; seed++)
            {
                var family = Grown(seed, 18);
                var house = family.Bloodline;
                var adult = house.Living.FirstOrDefault(p => house.CheckMatch(p) == MatchCheck.Ok);
                if (adult == null) continue;
                var suitors = house.SuitorsFor(adult);
                int index = kind == MatchKind.House ? suitors.Count - 1 : 0;
                Assert.That(suitors[index].Match, Is.EqualTo(kind));
                family.Record(new GaliosDen.Core.Runs.RunResult(GaliosDen.Core.Runs.RunOutcome.Escaped, 5000, 0, 2, 2, 0, 0));
                var step = house.Chronicle.Select(e => e.Text).ToList();
                string digest = ChronicleDigest.Line(18, house.Year, house.Chronicle);

                var spouse = family.ArrangeMatch(adult, index);
                Assert.That(spouse, Is.Not.Null);
                var lines = house.History.Where(e => e.Kind == ChronicleKind.Wedding && e.PersonId == adult.Id && e.OtherId == spouse.Id).ToList();
                Assert.That(lines, Has.Count.EqualTo(1), "one wedding line in the chronicle the tree shows");
                Assert.That(house.History.Last(), Is.SameAs(lines[0]), "the newest line");
                Assert.That(lines[0].Year, Is.EqualTo(house.Year));
                Assert.That(lines[0].Text, Does.Contain(adult.Name).And.Contain(spouse.Name).And.Contain(named));

                // The last step of years and its digest stay as they were: the match came after them.
                Assert.That(house.Chronicle.Select(e => e.Text), Is.EqualTo(step));
                Assert.That(ChronicleDigest.Line(18, house.Year, house.Chronicle), Is.EqualTo(digest));

                // Saved and loaded, the line is still there, word for word.
                var loaded = new Progression(family.ToSaveData()).Bloodline;
                Assert.That(loaded.History.Select(e => e.Text), Is.EqualTo(house.History.Select(e => e.Text)));
                return;
            }

            Assert.Fail("no unwed adult in 60 houses");
        }

        [Test]
        public void Weddings_on_their_own_and_the_founders_are_recorded()
        {
            var family = Grown(3, 30);
            var house = family.Bloodline;
            Assert.That(house.Founder.Match, Is.EqualTo(MatchKind.Outsider));
            Assert.That(house.Founder.WedYear, Is.Not.Null);
            Assert.That(FamilyWords.WeddingLine(house.Founder), Is.Null, "the founders wed before Year 1: the card tells no year");
            var wed = house.All.Where(p => p.IsBlood && p.IsWed && p != house.Founder).ToList();
            Assert.That(wed, Is.Not.Empty);
            Assert.That(wed.All(p => p.Match == MatchKind.OnTheirOwn && p.WedYear.HasValue && house.SpouseOf(p).Match == MatchKind.OnTheirOwn), Is.True);
        }

        /// <summary>A family whose founder can teach and whose eldest child can learn.</summary>
        private static (Progression family, Heir teacher, Heir pupil) Lessons(int seed)
        {
            var family = Grown(seed, 8);
            var house = family.Bloodline;
            var teacher = house.Founder;
            var pupil = house.ChildrenOf(teacher).Where(c => house.CanLearn(c)).OrderBy(c => c.BirthYear).First();
            return (family, teacher, pupil);
        }

        [Test]
        public void Who_may_teach_and_learn_and_how_many_pairs_the_yard_allows()
        {
            var (family, teacher, pupil) = Lessons(5);
            var house = family.Bloodline;
            var spouse = house.SpouseOf(teacher);
            Assert.That(family.TrainingPlaces, Is.EqualTo(1), "one pair without a Training Yard");
            Assert.That(family.CheckTeach(pupil, teacher), Is.EqualTo(TeachCheck.TeacherNotReady), "never been down");
            Assert.That(family.CheckTeach(spouse, pupil), Is.EqualTo(TeachCheck.TeacherNotReady), "married in");
            Assert.That(family.CheckTeach(teacher, spouse), Is.EqualTo(TeachCheck.PupilNotReady));
            Assert.That(family.CheckTeach(teacher, teacher), Is.EqualTo(TeachCheck.Unknown));
            Assert.That(family.CheckTeach(teacher, pupil), Is.EqualTo(TeachCheck.Ok));
            Assert.That(family.Teach(teacher, pupil), Is.True);
            Assert.That(house.PupilOf(teacher), Is.SameAs(pupil));
            Assert.That(house.TeacherOf(pupil), Is.SameAs(teacher));
            Assert.That(family.CheckTeach(teacher, pupil), Is.EqualTo(TeachCheck.TeacherBusy));
            Assert.That(house.History.Last().Kind, Is.EqualTo(ChronicleKind.LessonsBegun));
        }

        [Test]
        public void Finished_lessons_give_a_head_start_and_the_teachers_technique()
        {
            var (family, teacher, pupil) = Lessons(5);
            var house = family.Bloodline;
            int before = house.MightOf(pupil);
            family.Teach(teacher, pupil);
            var random = new SeededRandom(77);
            house.PassYears(random, null, null, 1);
            Assert.That(pupil.Training, Is.EqualTo(TrainingState.Training));
            Assert.That(pupil.TrainingDone, Is.EqualTo(1));
            house.PassYears(random, null, null, 1);
            Assert.That(pupil.Training, Is.EqualTo(TrainingState.Finished));
            Assert.That(pupil.TechniquePercent, Is.EqualTo(100));
            Assert.That(pupil.TaughtMight, Is.EqualTo(Bloodline.HeadStartFrom(teacher)).And.InRange(1, FamilyTuning.TaughtMightCap));
            Assert.That(pupil.TaughtClass, Is.EqualTo(teacher.Class));
            Assert.That(house.MightOf(pupil), Is.EqualTo(System.Math.Min(FamilyTuning.MightCap, before + pupil.TaughtMight)));
            Assert.That(house.Chronicle.Any(e => e.Kind == ChronicleKind.LessonsFinished && e.PersonId == pupil.Id), Is.True);
            Assert.That(house.MarksOf(pupil), Is.Empty, "lessons finished leave no mark");

            // The technique shows in the hero, themed on the teacher's class.
            var taught = HeroProfileBuilder.For(pupil).Build();
            pupil.Training = TrainingState.None;
            var plain = HeroProfileBuilder.For(pupil).Build();
            pupil.Training = TrainingState.Finished;
            Assert.That(Differs(taught, plain), Is.True, $"the {FamilyChoices.TechniqueName(teacher.Class)} changes the hero");
        }

        [Test]
        public void Every_class_teaches_its_own_small_technique()
        {
            var names = new HashSet<string>();
            foreach (var heroClass in AllClasses)
            {
                Assert.That(names.Add(FamilyChoices.TechniqueName(heroClass)), Is.True);
                Assert.That(FamilyChoices.TechniqueText(heroClass), Is.Not.Empty);
                var full = FamilyChoices.Technique(heroClass, 100);
                var half = FamilyChoices.Technique(heroClass, 50);
                Assert.That(full, Is.Not.SameAs(HeroModifier.None));
                double strength = full.DodgeWindowScale * full.PerfectScale * full.OutgoingScale * full.PotionHealScale - 1 + full.RunGoldPercent / 100.0;
                double halfStrength = half.DodgeWindowScale * half.PerfectScale * half.OutgoingScale * half.PotionHealScale - 1 + half.RunGoldPercent / 100.0;
                Assert.That(strength, Is.InRange(0.03, 0.16), heroClass + " stays small");
                Assert.That(halfStrength, Is.LessThan(strength).And.GreaterThan(0));
            }
        }

        [Test]
        public void A_teacher_who_falls_cuts_the_lessons_short_and_leaves_a_score_to_settle()
        {
            var (family, teacher, pupil) = Lessons(5);
            var house = family.Bloodline;
            family.Teach(teacher, pupil);
            var random = new SeededRandom(78);
            house.PassYears(random, null, null, 1);
            house.Send(teacher);
            house.EndRun(new HeirEnding(HeirFate.Fell, 6, "The Hexmother", 300, 0));
            house.PassYears(random, null, teacher, null);
            Assert.That(pupil.Training, Is.EqualTo(TrainingState.CutShort));
            Assert.That(pupil.TechniquePercent, Is.EqualTo(100 / FamilyTuning.TrainingSteps));
            Assert.That(pupil.TaughtMight, Is.EqualTo(Bloodline.HeadStartFrom(teacher) / FamilyTuning.TrainingSteps));
            var marks = house.MarksOf(pupil);
            Assert.That(marks.Select(m => m.Kind), Is.EquivalentTo(new[] { FamilyMarkKind.ScoreToSettle, FamilyMarkKind.UnfinishedLessons }));
            Assert.That(house.ScoreOf(pupil), Is.EqualTo("The Hexmother"));
            Assert.That(house.Chronicle.Any(e => e.Kind == ChronicleKind.LessonsCutShort && e.PersonId == pupil.Id), Is.True);

            var profile = family.BuildProfile(pupil, GaliosDen.Core.Modes.GameModeId.Bloodline);
            Assert.That(profile.ScoreAgainst("The Hexmother"), Is.EqualTo(1 + FamilyTuning.ScorePercent / 100.0).Within(1e-9));
            Assert.That(profile.ScoreAgainst("a Bone Archer"), Is.EqualTo(1));

            // A brother or sister under age also owes the Hexmother; a grown child does not.
            foreach (var child in house.ChildrenOf(teacher).Where(c => c != pupil))
            {
                bool young = teacher.DeathYear.Value - child.BirthYear < FamilyTuning.ComingOfAge;
                Assert.That(house.ScoreOf(child) != null, Is.EqualTo(young), child.Name);
            }
        }

        [Test]
        public void Lessons_left_early_when_the_pupil_goes_down()
        {
            var (family, teacher, pupil) = Lessons(5);
            var house = family.Bloodline;
            pupil.BirthYear = house.Year - FamilyTuning.ComingOfAge;
            family.Teach(teacher, pupil);
            house.PassYears(new SeededRandom(80), null, null, 1);
            house.Send(pupil);
            Assert.That(pupil.Training, Is.EqualTo(TrainingState.CutShort));
            Assert.That(pupil.TechniquePercent, Is.EqualTo(100 / FamilyTuning.TrainingSteps));
            Assert.That(house.ScoreOf(pupil), Is.Null);
            Assert.That(house.MarksOf(pupil).Single().Kind, Is.EqualTo(FamilyMarkKind.UnfinishedLessons));
            Assert.That(house.History.Last().Kind, Is.EqualTo(ChronicleKind.LessonsCutShort));
        }

        /// <summary>A pupil who went down early and whose teacher the Hexmother then took, years after the lessons.</summary>
        private static (Bloodline house, Heir teacher, Heir pupil) LeftBeforeTheFall()
        {
            var (family, teacher, pupil) = Lessons(5);
            var house = family.Bloodline;
            pupil.BirthYear = house.Year - FamilyTuning.ComingOfAge;
            family.Teach(teacher, pupil);
            house.PassYears(new SeededRandom(80), null, null, 1);
            house.Send(pupil);
            house.EndRun(new HeirEnding(HeirFate.Escaped, 4, null, 100, 100));
            house.PassYears(new SeededRandom(81), null, pupil, 3);
            house.Send(teacher);
            house.EndRun(new HeirEnding(HeirFate.Fell, 6, "The Hexmother", 300, 0));
            return (house, teacher, pupil);
        }

        [Test]
        public void A_teacher_who_falls_after_the_lessons_were_left_leaves_no_score()
        {
            var (house, teacher, pupil) = LeftBeforeTheFall();
            house.PassYears(new SeededRandom(82), null, teacher, 3);
            Assert.That(teacher.Fate, Is.EqualTo(HeirFate.Fell));
            Assert.That(house.ScoreOf(pupil), Is.Null, "the lessons had ended years before");
            Assert.That(house.MarksOf(pupil).Single().Kind, Is.EqualTo(FamilyMarkKind.UnfinishedLessons));

            // The year is kept in the save.
            var record = SaveMapper.SaveHeir(pupil);
            Assert.That(SaveMapper.LoadHeir(record).LessonsEnded, Is.EqualTo(pupil.LessonsEnded).And.Not.Null);
        }

        [Test]
        public void Lessons_left_in_an_old_save_leave_no_score_when_the_teacher_falls_later()
        {
            var (house, teacher, pupil) = LeftBeforeTheFall();
            pupil.LessonsEnded = null;
            house.PassYears(new SeededRandom(82), null, teacher, 3);
            Assert.That(house.ScoreOf(pupil), Is.Null);
        }

        [Test]
        public void A_room_that_took_a_parent_leaves_no_score_to_settle()
        {
            var family = Grown(9, 2);
            var house = family.Bloodline;
            var founder = house.Founder;
            var child = house.ChildrenOf(founder).OrderByDescending(c => c.BirthYear).First();
            string room = GaliosDen.Core.Minigames.MinigameCatalog.All[1].RoomName;
            house.Send(founder);
            house.EndRun(new HeirEnding(HeirFate.Fell, 3, room, 50, 0));
            house.PassYears(new SeededRandom(83), null, founder, 3);
            Assert.That(founder.DeathYear.Value - child.BirthYear, Is.LessThan(FamilyTuning.ComingOfAge));
            Assert.That(house.ScoreOf(child), Is.Null, "nobody meets a corridor in a duel");
        }

        [Test]
        public void The_heir_about_to_go_down_cannot_start_lessons()
        {
            var (family, teacher, pupil) = Lessons(5);
            var house = family.Bloodline;
            pupil.BirthYear = house.Year - FamilyTuning.ComingOfAge;
            Assert.That(family.CheckTeach(teacher, pupil), Is.EqualTo(TeachCheck.Ok));
            house.Send(pupil);
            Assert.That(family.CheckTeach(teacher, pupil), Is.EqualTo(TeachCheck.PupilNotReady), "chosen for the den: there is no time for lessons");
        }

        [Test]
        public void A_pupil_who_dies_frees_the_teacher_and_the_place()
        {
            var (family, teacher, pupil) = Lessons(5);
            var house = family.Bloodline;
            family.Teach(teacher, pupil);
            pupil.DieOfAge(house.Year);
            house.PassYears(new SeededRandom(84), null, null, 1);
            Assert.That(house.InTraining(), Is.Empty);
            Assert.That(house.PupilOf(teacher), Is.Null);
        }

        [Test]
        public void A_child_whose_parents_both_died_young_is_raised_by_the_house()
        {
            var family = Grown(9, 2);
            var house = family.Bloodline;
            var child = house.ChildrenOf(house.Founder).OrderByDescending(c => c.BirthYear).First();
            int before = house.MightOf(child);
            house.Founder.DieOfAge(house.Year);
            house.SpouseOf(house.Founder).DieOfAge(house.Year);
            Assert.That(house.MarksOf(child).Any(m => m.Kind == FamilyMarkKind.RaisedByTheHouse), Is.True);
            Assert.That(house.MarksOf(child).Any(m => m.Kind == FamilyMarkKind.ScoreToSettle), Is.False, "they died at home");
            Assert.That(house.MightOf(child), Is.EqualTo(before + FamilyTuning.RaisedMight));
            foreach (var mark in house.MarksOf(child))
            {
                Assert.That(mark.Title, Is.Not.Empty);
                Assert.That(mark.Effect, Is.Not.Empty);
            }
        }

        [Test]
        public void Choices_survive_a_save_and_an_old_save_reads_none()
        {
            var (family, teacher, pupil) = Lessons(5);
            family.Teach(teacher, pupil);
            family.Bloodline.PassYears(new SeededRandom(81), null, null, 1);
            var loaded = new Progression(family.ToSaveData());
            var house = loaded.Bloodline;
            Assert.That(house.TryGet(pupil.Id, out var again), Is.True);
            Assert.That(again.Training, Is.EqualTo(TrainingState.Training));
            Assert.That(again.TrainingDone, Is.EqualTo(1));
            Assert.That(again.TaughtClass, Is.EqualTo(teacher.Class));
            Assert.That(house.TeacherOf(again).Id, Is.EqualTo(teacher.Id));
            Assert.That(house.Founder.Match, Is.EqualTo(MatchKind.Outsider));
            Assert.That(house.Founder.WedYear, Is.EqualTo(family.Bloodline.Founder.WedYear));

            var record = SaveMapper.SaveHeir(pupil);
            record.match = null;
            record.wedKnown = false;
            record.teacherId = 0;
            record.training = null;
            record.taughtClass = null;
            var old = SaveMapper.LoadHeir(record);
            Assert.That(old.Match, Is.EqualTo(MatchKind.Unknown));
            Assert.That(old.WedYear, Is.Null);
            Assert.That(old.Training, Is.EqualTo(TrainingState.None));
            Assert.That(old.TeacherId, Is.EqualTo(Heir.NoParent));
            Assert.That(FamilyChoices.TechniqueOf(old), Is.SameAs(HeroModifier.None));
        }

        [Test]
        public void The_picker_never_offers_a_class_the_house_has_not_opened()
        {
            int lockedSpouses = 0, offered = 0;
            for (int seed = 1; seed <= 40; seed++)
            {
                var family = Grown(seed, 18);
                var house = family.Bloodline;
                family.Record(new GaliosDen.Core.Runs.RunResult(GaliosDen.Core.Runs.RunOutcome.Escaped, 20000, 0, 2, 2, 0, 0));
                foreach (var adult in house.Living.Where(p => house.CheckMatch(p) == MatchCheck.Ok).ToList())
                    family.ArrangeMatch(adult, 0);
                for (int step = 0; step < 3; step++)
                {
                    foreach (var person in family.Candidates)
                    {
                        offered++;
                        Assert.That(family.Manor.IsUnlocked(person.Class), Is.True,
                            $"seed {seed}: {person.Name} ({person.Kin}) is offered as a {person.Class}, a class the house has not opened");
                    }

                    lockedSpouses += house.Living.Count(p => !p.IsBlood && !family.Manor.IsUnlocked(p.Class));
                    house.PassYears(new SeededRandom((ulong)(seed * 7 + step)), null, house.Current, 8);
                }
            }

            Assert.That(offered, Is.GreaterThan(100), "the picker had people to offer");
            Assert.That(lockedSpouses, Is.GreaterThan(0), "some who married in brought a class the house has not opened, and were never offered");
        }

        private static bool Differs(GaliosDen.Core.Model.HeroProfile a, GaliosDen.Core.Model.HeroProfile b) =>
            a.OutgoingScale != b.OutgoingScale || a.Timing.PerfectScale != b.Timing.PerfectScale || a.Timing.DodgeScale != b.Timing.DodgeScale
            || a.PotionHealScale != b.PotionHealScale || a.RunGoldScale != b.RunGoldScale;
    }
}
