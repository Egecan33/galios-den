using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Simulation;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>The living family: time, ages, marriages, births, old age, might and who may go down.</summary>
    public sealed class LivingFamilyTests
    {
        private static Bloodline NewHouse(int seed = 1, INursery nursery = null) =>
            Bloodline.Found(nursery ?? new TestNursery(), new SeededRandom((ulong)seed));

        private static HeirEnding Escape(int floor = 4, params BossId[] bosses) =>
            new HeirEnding(HeirFate.Escaped, floor, null, 100, 100, bosses);

        private static HeirEnding Fall(int floor = 2) => new HeirEnding(HeirFate.Fell, floor, "Zombie", 50, 0);

        private static RunReport Run(RunOutcome outcome, int floor = 4, int gold = 100) =>
            new RunReport { Mode = GameModeId.Bloodline, Outcome = outcome, Floor = floor, GoldCarried = gold };

        [Test]
        public void A_new_house_is_a_founder_a_spouse_from_another_house_and_two_small_children()
        {
            var house = NewHouse();
            var founder = house.Founder;
            var spouse = house.SpouseOf(founder);

            Assert.That(house.Year, Is.EqualTo(FamilyTuning.FoundingYear));
            Assert.That(house.AgeOf(founder), Is.EqualTo(FamilyTuning.FounderAge));
            Assert.That(spouse, Is.Not.Null);
            Assert.That(spouse.Kin, Is.EqualTo(Kin.MarriedIn));
            Assert.That(spouse.House, Is.Not.Null.And.Not.EqualTo(house.FamilyName));
            Assert.That(house.SpouseOf(spouse), Is.SameAs(founder));
            var children = house.ChildrenOf(founder);
            Assert.That(children.Select(c => house.AgeOf(c)), Is.EqualTo(FamilyTuning.FoundingChildrenAges));
            Assert.That(children.All(c => c.OtherParentId == spouse.Id && c.Generation == 2 && c.IsBlood), Is.True);
            Assert.That(house.ChildrenOf(spouse), Is.EqualTo(children), "a spouse's children are the couple's");
            Assert.That(house.Candidates(), Is.EqualTo(new[] { founder }), "only the founder is of age");
        }

        [Test]
        public void Someone_who_married_in_can_never_be_sent_down_and_neither_can_the_dead_or_children()
        {
            var house = NewHouse();
            var spouse = house.SpouseOf(house.Founder);
            var child = house.ChildrenOf(house.Founder)[0];

            Assert.That(house.CheckSend(spouse), Is.EqualTo(SendCheck.NotOfTheBlood));
            Assert.Throws<InvalidOperationException>(() => house.Send(spouse));
            Assert.That(house.CheckSend(child), Is.EqualTo(SendCheck.TooYoung));
            Assert.Throws<InvalidOperationException>(() => house.Send(child));
            Assert.That(house.CheckSend(HeirGenerator.Stranger(99, 1, new SeededRandom(3))), Is.EqualTo(SendCheck.Unknown));

            house.EndRun(Fall());
            house.PassYears(new SeededRandom(4));
            Assert.That(house.CheckSend(house.Founder), Is.EqualTo(SendCheck.Dead));
            Assert.That(house.Candidates().Any(p => !p.IsBlood), Is.False);
        }

        [Test]
        public void Every_descent_takes_three_to_five_years_and_everyone_ages()
        {
            var seen = new HashSet<int>();
            for (int seed = 1; seed <= 40; seed++)
            {
                var house = NewHouse(seed);
                int before = house.Year;
                var child = house.ChildrenOf(house.Founder)[0];
                int age = house.AgeOf(child);
                house.EndRun(Escape());
                var chronicle = house.PassYears(new SeededRandom((ulong)seed * 7));
                int step = house.Year - before;
                seen.Add(step);
                Assert.That(step, Is.InRange(FamilyTuning.YearsPerDescentMin, FamilyTuning.YearsPerDescentMax));
                Assert.That(house.AgeOf(child), Is.EqualTo(age + step));
                Assert.That(chronicle[0].Kind, Is.EqualTo(ChronicleKind.YearsPassed));
                Assert.That(chronicle[0].Text, Does.Contain("Year " + house.Year + " of the House"));
            }

            Assert.That(seen, Is.EquivalentTo(new[] { 3, 4, 5 }));
        }

        [Test]
        public void The_heir_who_came_home_lives_and_can_go_down_again_with_their_deeds_kept()
        {
            var house = NewHouse();
            var founder = house.Founder;
            house.EndRun(Escape(6, BossId.Galio));
            house.PassYears(new SeededRandom(2));

            Assert.That(founder.IsAlive, Is.True);
            Assert.That(house.AwaitingChoice, Is.True);
            Assert.That(house.Candidates(), Has.Member(founder));
            house.Send(founder);
            Assert.That(house.AwaitingChoice, Is.False);
            house.EndRun(Escape(3));

            Assert.That(founder.Descents, Is.EqualTo(2));
            Assert.That(founder.DeepestFloor, Is.EqualTo(6));
            Assert.That(founder.Seasons, Is.EqualTo(3), "floor 6 and Gabalio, then floor 3");
            Assert.That(founder.BossesDefeated, Is.EqualTo(new[] { BossId.Galio }));
        }

        [Test]
        public void A_fall_is_death_dated_to_the_descent()
        {
            var house = NewHouse();
            house.EndRun(Fall());
            house.PassYears(new SeededRandom(9), null, house.Founder);
            Assert.That(house.Founder.IsAlive, Is.False);
            Assert.That(house.Founder.DeathYear, Is.Not.Null);
            Assert.That(house.Founder.DiedOfAge, Is.False);
        }

        [Test]
        public void The_old_die_at_home_at_their_lifespan_and_the_chronicle_says_so()
        {
            var house = NewHouse();
            var spouse = house.SpouseOf(house.Founder);
            int dies = spouse.BirthYear + spouse.Lifespan;
            var events = new List<ChronicleEvent>();
            var random = new SeededRandom(5);
            house.EndRun(Escape());
            while (house.Year < dies)
            {
                events.AddRange(house.PassYears(random));
                house.Send(house.Candidates()[0]);
                house.EndRun(Escape());
            }

            Assert.That(spouse.IsAlive, Is.False);
            Assert.That(spouse.DiedOfAge, Is.True);
            Assert.That(spouse.DeathYear, Is.EqualTo(dies));
            var death = events.Single(e => e.Kind == ChronicleKind.DeathOfAge && e.PersonId == spouse.Id);
            Assert.That(death.Text, Does.Contain(spouse.Name).And.Contain("old age"));
            Assert.That(spouse.Story(), Does.Contain("Died of old age at " + spouse.Lifespan));
        }

        [Test]
        public void Children_come_of_age_at_sixteen_and_become_playable()
        {
            var house = NewHouse();
            var eldest = house.ChildrenOf(house.Founder)[0];
            var events = new List<ChronicleEvent>();
            var random = new SeededRandom(11);
            while (house.AgeOf(eldest) < FamilyTuning.ComingOfAge)
            {
                Assert.That(house.Candidates(), Has.No.Member(eldest));
                house.EndRun(Escape());
                events.AddRange(house.PassYears(random));
                house.Send(house.Founder);
            }

            Assert.That(events.Count(e => e.Kind == ChronicleKind.ComingOfAge && e.PersonId == eldest.Id), Is.EqualTo(1));
            Assert.That(house.Candidates(), Has.Member(eldest));
        }

        [Test]
        public void Children_are_born_to_couples_over_time_and_a_couple_never_has_more_than_the_nursery_allows()
        {
            for (int cap = 3; cap <= 5; cap++)
            {
                int couples = 0;
                int children = 0;
                for (int seed = 1; seed <= 12; seed++)
                {
                    var house = NewHouse(seed, new TestNursery(cap));
                    var random = new SeededRandom((ulong)(seed * 31 + cap));
                    for (int step = 0; step < 30; step++)
                    {
                        house.EndRun(Escape());
                        house.PassYears(random);
                        house.Send(house.Candidates()[0]);
                    }

                    foreach (var parent in house.All.Where(p => p.IsBlood && p.IsWed))
                    {
                        var kids = house.ChildrenOf(parent).Where(c => c.OtherParentId == parent.SpouseId).ToList();
                        Assert.That(kids.Count, Is.LessThanOrEqualTo(cap), $"cap {cap}, seed {seed}");
                        Assert.That(kids.All(k => k.Generation == parent.Generation + 1), Is.True);
                        if (house.AgeOf(parent) > FamilyTuning.FertileUntil + 5 || !parent.IsAlive)
                        {
                            couples++;
                            children += kids.Count;
                        }
                    }

                    Assert.That(house.LivingBlood, Is.LessThanOrEqualTo(FamilyTuning.HouseRoom + 1));
                }

                double mean = (double)children / Math.Max(1, couples);
                TestContext.WriteLine($"cap {cap}: {couples} couples, {mean:F2} children each");
                Assert.That(mean, Is.InRange(1.0, 4.0), $"cap {cap}");
            }
        }

        [Test]
        public void A_child_takes_after_both_parents_and_says_which_gene_came_from_whom()
        {
            var kaan = new Heir(1, Heir.NoParent, 1, "Kaan", HeroClassId.Duelist, new[] { GeneId.EagleEye, GeneId.Lucky }, null, LineageTestKit.ParentLook);
            var elif = new Heir(2, Heir.NoParent, 1, "Elif", HeroClassId.Bard, new[] { GeneId.EagleEye, GeneId.IronGut }, null, new Look(0, 0, 0, 0, 0, 1), Kin.MarriedIn, house: "Merrow");
            int trueBred = 0, fromKaan = 0, fromElif = 0;
            for (int seed = 1; seed <= 200; seed++)
            {
                var child = FamilyBreeding.Child(kaan, elif, 10, 30, TestNursery.AllClasses, new SeededRandom((ulong)seed), null);
                Assert.That(child.ParentId, Is.EqualTo(kaan.Id));
                Assert.That(child.OtherParentId, Is.EqualTo(elif.Id));
                Assert.That(child.Look.crestColor, Is.EqualTo(kaan.Look.crestColor), "the house's crest");
                foreach (var gene in child.InheritedGenes) Assert.That(kaan.Genes, Does.Contain(gene));
                foreach (var gene in child.FromOtherParent) Assert.That(elif.Genes, Does.Contain(gene));
                if (child.IsTrueBred(GeneId.EagleEye))
                {
                    trueBred++;
                    Assert.That(child.IsInherited(GeneId.EagleEye) && child.IsFromOtherParent(GeneId.EagleEye), Is.True);
                    Assert.That(child.BloodMight, Is.EqualTo(FamilyTuning.BloodPerTrueBred));
                }

                if (child.IsInherited(GeneId.Lucky)) fromKaan++;
                if (child.IsFromOtherParent(GeneId.IronGut)) fromElif++;
                Assert.That(child.Lifespan, Is.InRange(FamilyTuning.LifespanFloor, FamilyTuning.LifespanCeiling));
            }

            Assert.That(trueBred, Is.InRange(100, 170), "a gene both carry runs true about 70% of the time");
            Assert.That(fromKaan, Is.GreaterThan(10));
            Assert.That(fromElif, Is.GreaterThan(10));
        }

        [Test]
        public void Blood_runs_stronger_after_proven_parents_up_to_its_cap()
        {
            var parent = new Heir(1, Heir.NoParent, 1, "Kaan", HeroClassId.Knight, null, null, LineageTestKit.ParentLook);
            var spouse = new Heir(2, Heir.NoParent, 1, "Elif", HeroClassId.Knight, null, null, LineageTestKit.ParentLook, Kin.MarriedIn, house: "Merrow");
            Assert.That(FamilyBreeding.Child(parent, spouse, 3, 0, TestNursery.AllClasses, new SeededRandom(1), null).BloodMight, Is.Zero, "an unproven parent passes nothing on");

            parent.End(Escape(5));
            spouse.Renown = 1;
            Assert.That(parent.IsProven, Is.True);
            var child = FamilyBreeding.Child(parent, spouse, 3, 0, TestNursery.AllClasses, new SeededRandom(1), null);
            Assert.That(child.BloodMight - 2 * child.TrueBred.Count, Is.EqualTo(FamilyTuning.BloodPerProvenParent + 1));

            parent.BloodMight = FamilyTuning.BloodCap;
            Assert.That(FamilyBreeding.Child(parent, spouse, 3, 0, TestNursery.AllClasses, new SeededRandom(1), null).BloodMight, Is.EqualTo(FamilyTuning.BloodCap));
        }

        [Test]
        public void Veterans_grow_stronger_with_seasons_great_age_takes_some_back_and_might_is_capped()
        {
            var house = NewHouse();
            var founder = house.Founder;
            Assert.That(house.MightOf(founder), Is.Zero);
            for (int i = 0; i < 5; i++)
            {
                house.EndRun(Escape(9, BossId.Galio, BossId.Hexmother));
                house.PassYears(new SeededRandom((ulong)i), years: 1);
                house.Send(founder);
            }

            Assert.That(founder.Seasons, Is.EqualTo(15));
            Assert.That(house.VeteranMightOf(founder), Is.EqualTo(FamilyTuning.VeteranCap));
            founder.BloodMight = FamilyTuning.BloodCap;
            Assert.That(house.MightOf(founder), Is.EqualTo(Math.Min(FamilyTuning.MightCap, FamilyTuning.BloodCap + FamilyTuning.VeteranCap)), "blood and veteran together stop at the cap");

            founder.BloodMight = 0;
            founder.BirthYear = house.Year - 60;
            Assert.That(house.VeteranMightOf(founder), Is.EqualTo(FamilyTuning.VeteranCap - 2), "sixty takes two points back");
            founder.BirthYear = house.Year - 89;
            Assert.That(house.VeteranMightOf(founder), Is.EqualTo(Math.Max(FamilyTuning.VeteranFloor, FamilyTuning.VeteranCap - 7)));
            founder.Lifespan = 200;
            founder.BirthYear = house.Year - 150;
            Assert.That(house.MightOf(founder), Is.EqualTo(FamilyTuning.MightFloor));
        }

        [Test]
        public void Might_scales_max_hp_and_damage_in_the_family_modes_only()
        {
            var plain = Progression.NewGame(new SeededRandom(3));
            var heir = plain.Bloodline.Current;
            var before = plain.BuildProfile(heir, GameModeId.Bloodline);
            heir.BloodMight = 5;
            var after = plain.BuildProfile(heir, GameModeId.Bloodline);

            Assert.That(after.Might, Is.EqualTo(5));
            Assert.That(after.MaxHp, Is.EqualTo(before.MaxHp * 1.05).Within(1));
            Assert.That(after.OutgoingScale, Is.EqualTo(before.OutgoingScale * 1.05).Within(1e-9));
            Assert.That(plain.BuildProfile(heir, GameModeId.Classic).Might, Is.Zero);
            Assert.That(plain.BuildProfile(HeirGenerator.Stranger(0, 1, new SeededRandom(1)), GameModeId.DailyDen).Might, Is.Zero, "the Daily Den's guest has no family");
        }

        [Test]
        public void A_match_shows_suitors_that_stay_put_weds_the_pair_and_takes_the_dowry()
        {
            var family = Progression.NewGame(new SeededRandom(8));
            var house = family.Bloodline;
            var founder = house.Founder;
            var child = house.ChildrenOf(founder)[0];
            Assert.That(family.CheckMatch(founder, 0), Is.EqualTo(MatchCheck.AlreadyWed));
            Assert.That(family.CheckMatch(child, 0), Is.EqualTo(MatchCheck.TooYoung));
            Assert.That(family.CheckMatch(house.SpouseOf(founder), 0), Is.EqualTo(MatchCheck.NotOfTheBlood));

            child.BirthYear = house.Year - 20;
            var suitors = family.Suitors(child);
            Assert.That(suitors.Count, Is.EqualTo(FamilyTuning.Suitors + FamilyTuning.HouseSuitors));
            Assert.That(family.Suitors(child).Select(s => s.Title), Is.EqualTo(suitors.Select(s => s.Title)), "the sheet cannot be rerolled by leaving it");
            var outsiders = suitors.Where(s => s.Match == MatchKind.Outsider).ToList();
            Assert.That(outsiders.Count, Is.EqualTo(FamilyTuning.Suitors));
            Assert.That(outsiders.All(s => s.Kin == Kin.MarriedIn && s.House != house.FamilyName && s.Genes.Count <= 2), Is.True);
            Assert.That(suitors.Where(s => s.Match == MatchKind.House).All(s => s.Kin == Kin.MarriedIn && s.House == house.FamilyName && s.Renown == 0), Is.True, "the house suitor is a cousin of the house");
            foreach (var suitor in suitors) Assert.That(suitor.Dowry, Is.EqualTo(FamilyBreeding.DowryOf(suitor)));

            int priciest = Enumerable.Range(0, suitors.Count).OrderByDescending(i => suitors[i].Dowry).First();
            if (suitors[priciest].Dowry > 0) Assert.That(family.CheckMatch(child, priciest), Is.EqualTo(MatchCheck.NeedsGold));

            family.Record(new RunResult(RunOutcome.Escaped, 5000, 0, 2, 2, 0, 0));
            Assert.That(family.Year, Is.EqualTo(house.Year), "a first-edition run passes no years");
            int wallet = family.Wallet;
            var spouse = family.ArrangeMatch(child, priciest);
            Assert.That(spouse, Is.Not.Null);
            Assert.That(spouse.Name, Is.EqualTo(suitors[priciest].Name));
            Assert.That(family.Wallet, Is.EqualTo(wallet - spouse.Dowry));
            Assert.That(house.SpouseOf(child), Is.SameAs(spouse));
            Assert.That(house.CheckSend(spouse), Is.EqualTo(SendCheck.NotOfTheBlood));
            Assert.That(family.CheckMatch(child, 0), Is.EqualTo(MatchCheck.AlreadyWed));
        }

        private static List<string> Sheet(Bloodline house, Heir person) =>
            house.SuitorsFor(person).Select(s => $"{s.Name} of {s.House}, {s.Class}, {string.Join("+", s.Genes)}, {s.Dowry}").ToList();

        [Test]
        public void Suitors_stay_who_they_are_when_someone_else_weds_or_comes_home()
        {
            int moved = 0;
            for (int seed = 1; seed <= 40; seed++)
            {
                var house = NewHouse(seed, new TestNursery(4, 0));
                var children = house.ChildrenOf(house.Founder);
                foreach (var child in children) child.BirthYear = house.Year - 20;
                var before = Sheet(house, children[0]);
                string wed = house.Match(children[1], 0).Name;
                house.WelcomeClass(HeroClassId.Bard);
                var after = Sheet(house, children[0]);

                // Only a suitor who shares a name with someone just come into the house takes another.
                var names = house.Living.Select(p => p.Name).ToList();
                Assert.That(names, Has.Member(wed));
                for (int i = 0; i < before.Count; i++)
                {
                    string name = before[i].Substring(0, before[i].IndexOf(" of ", StringComparison.Ordinal));
                    if (names.Contains(name))
                    {
                        moved++;
                        Assert.That(after[i], Is.Not.EqualTo(before[i]), "no two living people share a name");
                    }
                    else
                    {
                        Assert.That(after[i], Is.EqualTo(before[i]), $"seed {seed}, suitor {i}");
                    }
                }
            }

            Assert.That(moved, Is.LessThan(20), "a rare case");
        }

        [Test]
        public void A_new_name_for_the_house_does_not_call_new_suitors()
        {
            var house = NewHouse(4, new TestNursery(3, 0));
            house.Rename("Lanternreach");
            var child = house.ChildrenOf(house.Founder)[0];
            child.BirthYear = house.Year - 20;
            var before = house.SuitorsFor(child).Take(FamilyTuning.Suitors).Select(s => s.Name + " " + s.House + " " + string.Join("+", s.Genes)).ToList();
            Assert.That(house.Rename("Tideborn"), Is.EqualTo(HouseNameCheck.Ok));
            Assert.That(house.SuitorsFor(child).Take(FamilyTuning.Suitors).Select(s => s.Name + " " + s.House + " " + string.Join("+", s.Genes)), Is.EqualTo(before));

            // A suitor's house is never the family's own.
            house.Rename(house.SuitorsFor(child)[0].House);
            foreach (var suitor in house.SuitorsFor(child).Take(FamilyTuning.Suitors)) Assert.That(suitor.House, Is.Not.EqualTo(house.FamilyName));
        }

        [Test]
        public void Suitors_stay_through_a_new_house_name_and_a_reload()
        {
            var family = Progression.NewGame(new SeededRandom(6));
            var house = family.Bloodline;
            house.Rename("Lanternreach");
            var child = house.ChildrenOf(house.Founder)[0];
            child.BirthYear = house.Year - 20;
            var before = house.SuitorsFor(child).Take(FamilyTuning.Suitors).Select(s => s.Name + " " + s.House + " " + s.Dowry).ToList();
            house.Rename("Tideborn");
            var loaded = new Progression(family.ToSaveData()).Bloodline;
            Assert.That(loaded.TryGet(child.Id, out var again), Is.True);
            Assert.That(loaded.SuitorsFor(again).Take(FamilyTuning.Suitors).Select(s => s.Name + " " + s.House + " " + s.Dowry), Is.EqualTo(before));
        }

        [Test]
        public void New_suitors_need_the_nurserys_reroll_and_change_the_sheet_once_between_descents()
        {
            var plain = NewHouse(4, new TestNursery(3, 0));
            Assert.That(plain.CanCallNewSuitors, Is.False);
            Assert.Throws<InvalidOperationException>(() => plain.CallNewSuitors());

            var house = NewHouse(4, new TestNursery(4, 1));
            var child = house.ChildrenOf(house.Founder)[0];
            child.BirthYear = house.Year - 20;
            var first = house.SuitorsFor(child).Select(s => s.Title).ToList();
            house.CallNewSuitors();
            Assert.That(house.SuitorsFor(child).Select(s => s.Title), Is.Not.EqualTo(first));
            Assert.That(house.CanCallNewSuitors, Is.False);
            house.EndRun(Escape());
            house.PassYears(new SeededRandom(1));
            Assert.That(house.CanCallNewSuitors, Is.True, "the call comes back when the years pass");
        }

        [Test]
        public void The_house_never_stalls_years_roll_until_a_child_comes_of_age()
        {
            var house = NewHouse();
            house.EndRun(Fall());
            var chronicle = house.PassYears(new SeededRandom(3), null, house.Founder);
            Assert.That(house.Candidates(), Is.Not.Empty);
            Assert.That(house.Candidates().All(c => c.IsBlood && c.Kin == Kin.Blood), Is.True);
            Assert.That(chronicle.Count(e => e.Kind == ChronicleKind.YearsPassed), Is.GreaterThan(1), "more years rolled");
            Assert.That(chronicle.Any(e => e.Kind == ChronicleKind.ComingOfAge), Is.True);
        }

        [Test]
        public void With_no_one_of_the_blood_left_a_cadet_cousin_answers_the_summons()
        {
            var none = Array.Empty<GeneId>();
            var lone = Bloodline.Restore(new TestNursery(), "Demir",
                new[] { new Heir(1, Heir.NoParent, 1, "Aras", HeroClassId.Knight, none, none, LineageTestKit.ParentLook) }, 1);
            lone.Founder.BirthYear = lone.Year - 30;
            lone.Founder.Lifespan = 70;
            lone.EndRun(Fall());
            var chronicle = lone.PassYears(new SeededRandom(2), null, lone.Founder);

            var cadet = lone.Candidates().Single();
            Assert.That(cadet.Kin, Is.EqualTo(Kin.Cadet));
            Assert.That(cadet.IsBlood, Is.True);
            Assert.That(cadet.HasParent, Is.False);
            Assert.That(lone.ParentsLine(cadet), Does.Contain("cadet branch"));
            Assert.That(chronicle.Last().Kind, Is.EqualTo(ChronicleKind.CadetSummoned));
            Assert.That(chronicle.Last().Text, Does.Contain(cadet.Name).And.Contain("cadet branch"));
            lone.Send(cadet);
            Assert.That(lone.Current, Is.SameAs(cadet));
        }

        [Test]
        public void A_run_ends_with_the_chronicle_of_its_years_and_new_people_enter_the_codex()
        {
            var family = Progression.NewGame(new SeededRandom(21));
            int before = family.Bloodline.Year;
            var summary = family.Record(Run(RunOutcome.Escaped));
            Assert.That(summary.Chronicle, Is.Not.Empty);
            Assert.That(summary.Chronicle[0].Kind, Is.EqualTo(ChronicleKind.YearsPassed));
            Assert.That(family.Year, Is.GreaterThan(before));
            Assert.That(family.Chronicle.Select(e => e.Text), Is.EqualTo(summary.Chronicle.Select(e => e.Text)));

            // The run summary says how many years passed and what year it is now, so the Hall's jump is explained.
            Assert.That(summary.YearsPassed, Is.EqualTo(family.Year - before));
            Assert.That(summary.Year, Is.EqualTo(family.Year));
            Assert.That(summary.YearsLine, Does.Contain(summary.YearsPassed + " years pass at home").And.Contain("Year " + family.Year));
            Assert.That(family.NeedsHeir, Is.True);
            Assert.That(family.Candidates, Has.Member(family.Bloodline.Founder), "the founder came home");
            foreach (var person in family.Bloodline.All.Where(p => p.Genes.Count > 0))
            {
                foreach (var gene in person.Genes) Assert.That(family.Codex.FirstSeenBy(gene), Is.Not.Null);
            }
        }

        [Test]
        public void The_bot_sends_the_strongest_living_adult_and_arranges_matches()
        {
            var family = Progression.NewGame(new SeededRandom(5));
            var house = family.Bloodline;
            family.Record(Run(RunOutcome.Escaped, 4, 4000));
            foreach (var other in house.Candidates()) other.BloodMight = 0;
            var eldest = house.ChildrenOf(house.Founder)[0];
            eldest.BirthYear = house.Year - 20;
            eldest.BloodMight = 8;
            Assert.That(FamilyBot.Strongest(family), Is.SameAs(eldest));
            Assert.That(FamilyBot.SendStrongest(family), Is.SameAs(eldest));
            Assert.That(family.NeedsHeir, Is.False);

            FamilyBot.ArrangeMatches(family);
            Assert.That(eldest.IsWed, Is.True);
        }

        [Test]
        public void The_latest_forty_chronicle_lines_are_saved_with_the_family()
        {
            var family = Progression.NewGame(new SeededRandom(21));
            for (int i = 0; i < 30 && family.ChronicleKept.Count < FamilyTuning.ChronicleKept; i++)
            {
                if (family.NeedsHeir) FamilyBot.SendStrongest(family);
                FamilyBot.ArrangeMatches(family);
                family.Record(Run(i % 3 == 2 ? RunOutcome.Fallen : RunOutcome.Escaped, 5, 600));
            }

            var kept = family.ChronicleKept;
            Assert.That(kept.Count, Is.EqualTo(FamilyTuning.ChronicleKept), "thirty descents tell more than forty lines");
            var last = family.Chronicle;
            Assert.That(kept.Skip(kept.Count - last.Count).Select(e => e.Text), Is.EqualTo(last.Select(e => e.Text)), "the newest lines are the last step's");

            var saved = family.ToSaveData();
            Assert.That(saved.bloodline.chronicle.Count, Is.EqualTo(FamilyTuning.ChronicleKept));
            var loaded = new Progression(saved);
            var back = loaded.ChronicleKept;
            Assert.That(back.Count, Is.EqualTo(kept.Count));
            for (int i = 0; i < kept.Count; i++)
            {
                Assert.That(back[i].Kind, Is.EqualTo(kept[i].Kind));
                Assert.That(back[i].Year, Is.EqualTo(kept[i].Year));
                Assert.That(back[i].PersonId, Is.EqualTo(kept[i].PersonId));
                Assert.That(back[i].OtherId, Is.EqualTo(kept[i].OtherId));
                Assert.That(back[i].Text, Is.EqualTo(kept[i].Text));
            }

            // A save from before the chronicle was kept has no list at all.
            saved.bloodline.chronicle = null;
            Assert.That(new Progression(saved).ChronicleKept, Is.Empty);
            saved.bloodline.chronicle = new System.Collections.Generic.List<ChronicleRecord> { new ChronicleRecord { kind = "NoSuchKind", text = "?" }, new ChronicleRecord { kind = "Birth", year = 3, text = " " } };
            Assert.That(new Progression(saved).ChronicleKept, Is.Empty, "a bad line is skipped");
        }

        [Test]
        public void The_living_family_survives_a_save_and_load()
        {
            var family = Progression.NewGame(new SeededRandom(13));
            for (int i = 0; i < 12; i++)
            {
                if (family.NeedsHeir) FamilyBot.SendStrongest(family);
                FamilyBot.ArrangeMatches(family);
                family.Record(Run(i % 3 == 2 ? RunOutcome.Fallen : RunOutcome.Escaped, 5, 600));
            }

            var saved = family.ToSaveData();
            Assert.That(saved.bloodline.livingVersion, Is.EqualTo(SaveMapper.LivingVersion));
            var loaded = new Progression(saved);
            var a = family.Bloodline;
            var b = loaded.Bloodline;
            Assert.That(b.Year, Is.EqualTo(a.Year));
            Assert.That(b.All.Count, Is.EqualTo(a.All.Count));
            foreach (var person in a.All)
            {
                var copy = b.Get(person.Id);
                Assert.That(copy.Kin, Is.EqualTo(person.Kin));
                Assert.That(copy.SpouseId, Is.EqualTo(person.SpouseId));
                Assert.That(copy.OtherParentId, Is.EqualTo(person.OtherParentId));
                Assert.That(copy.BirthYear, Is.EqualTo(person.BirthYear));
                Assert.That(copy.DeathYear, Is.EqualTo(person.DeathYear));
                Assert.That(copy.Seasons, Is.EqualTo(person.Seasons));
                Assert.That(copy.House, Is.EqualTo(person.House));
                Assert.That(copy.TrueBred, Is.EqualTo(person.TrueBred));
                Assert.That(b.MightOf(copy), Is.EqualTo(a.MightOf(person)));
            }

            Assert.That(SaveTests.SaveText.Of(loaded.ToSaveData()), Is.EqualTo(SaveTests.SaveText.Of(saved)));
        }
    }
}
