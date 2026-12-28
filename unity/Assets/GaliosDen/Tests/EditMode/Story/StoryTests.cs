using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Locale;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Story;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests.Story
{
    /// <summary>Who says what now: the lines, what each warden remembers, and that none of it touches a seed.</summary>
    public sealed class WardenLineTests
    {
        private static readonly StoryMoment[] Moments = (StoryMoment[])Enum.GetValues(typeof(StoryMoment));

        private static Progression NewFamily(ulong seed = 21) => Progression.NewGame(new SeededRandom(seed));

        private static RunReport Fell(BossId boss, int? floor = null)
        {
            var report = new RunReport { Outcome = RunOutcome.Fallen, Floor = floor ?? Math.Max(18, StoryFacts.HomeFloor(boss)), KillerName = BossCatalog.Get(boss).Name };
            if (floor == null && StoryFacts.HomeFloor(boss) > 0) report.Floor = StoryFacts.HomeFloor(boss);
            Meet(report, boss);
            return report;
        }

        private static RunReport Escaped(int floor, params BossId[] beaten)
        {
            var report = new RunReport { Outcome = RunOutcome.Escaped, Floor = floor, GoldCarried = 100 };
            foreach (var boss in beaten)
            {
                Meet(report, boss);
                report.Stats.BossesDefeated.Add(boss);
            }

            return report;
        }

        private static void Meet(RunReport report, BossId boss)
        {
            string id = BossCatalog.Get(boss).EnemyId;
            report.Stats.EnemiesMet.Add(id);
            report.Stats.Meet(CodexKnowledge.EnemyKey(id));
        }

        /// <summary>The run so far when the boss walks in: this meeting is already counted, as <see cref="Run"/> does it.</summary>
        private static RunStats AtTheBoss(BossId boss, params BossId[] beaten)
        {
            var stats = new RunStats();
            stats.Meet(CodexKnowledge.EnemyKey(BossCatalog.Get(boss).EnemyId));
            stats.BossesDefeated.AddRange(beaten);
            return stats;
        }

        private static Heir Next(Progression family, Func<Heir, bool> who = null)
        {
            var heir = family.Bloodline.Candidates().First(who ?? (_ => true));
            family.Bloodline.Send(heir);
            return heir;
        }

        // The tables

        [Test]
        public void Every_line_has_an_id_of_its_own_and_says_something_of_its_own()
        {
            var lines = WardenLines.All;
            Assert.That(lines.Select(l => l.Id).Distinct().Count(), Is.EqualTo(lines.Count));
            Assert.That(lines.Select(l => l.Text).Distinct().Count(), Is.EqualTo(lines.Count));
            foreach (var line in lines)
            {
                Assert.That(line.Id, Does.Match("^[a-z0-9.]+$"), line.Id);
                Assert.That(WardenLines.Find(line.Id), Is.SameAs(line));
            }

            Assert.That(WardenLines.Find("nobody"), Is.Null);
        }

        [Test]
        public void There_is_enough_to_say_for_dozens_of_meetings()
        {
            int Of(StorySpeaker who) => WardenLines.All.Count(l => l.Speaker == who);
            Assert.That(Of(StorySpeaker.Galio), Is.GreaterThanOrEqualTo(40));
            foreach (var who in new[] { StorySpeaker.Hexmother, StorySpeaker.Colossus, StorySpeaker.ShadeKnight, StorySpeaker.FirstKeeper, StorySpeaker.UltimateGalio })
            {
                Assert.That(Of(who), Is.GreaterThanOrEqualTo(12), who.ToString());
            }
        }

        [Test]
        public void A_line_for_a_voice_has_no_name_and_no_number_in_it()
        {
            foreach (var line in WardenLines.All.Where(l => l.Voiced))
            {
                Assert.That(line.Text, Does.Not.Match("[0-9{}]"), line.Id);
            }
        }

        [Test]
        public void Lines_are_short_enough_to_be_said_before_the_first_challenge()
        {
            foreach (var line in WardenLines.All) Assert.That(line.Text.Length, Is.LessThanOrEqualTo(90), line.Id);
        }

        [Test]
        public void No_line_uses_the_words_of_a_prophecy_or_a_dash()
        {
            var texts = WardenLines.All.Select(l => l.Text).Concat(LedgerPages.All.Select(p => p.Text));
            foreach (string text in texts) Assert.That(text.ToLowerInvariant(), Does.Not.Match("destin|prophe|chosen|fate|\u2014|\u2013"), text);
        }

        [Test]
        public void Nobody_is_ever_lost_for_words()
        {
            foreach (var facts in Meetings())
            {
                foreach (var who in StorySpeakers.All)
                {
                    foreach (var moment in Moments)
                    {
                        if (who == StorySpeaker.Shade && (moment == StoryMoment.Phase || moment == StoryMoment.Victory)) continue;
                        if (moment == StoryMoment.Phase && !StoryPicker.SpeaksAt(who, facts)) continue;
                        var line = StoryPicker.Pick(who, moment, facts, new StoryBook());
                        Assert.That(line, Is.Not.Null, who + " " + moment);
                        Assert.That(line.Words(facts), Does.Not.Contain("{"), line.Id);
                    }
                }
            }
        }

        /// <summary>A spread of meetings: strangers, regulars, the bereaved, the end and after.</summary>
        private static IEnumerable<StoryFacts> Meetings()
        {
            foreach (int met in new[] { 0, 1, 4, 9, 20, 50 })
            {
                foreach (int beaten in new[] { 0, 3 })
                {
                    foreach (int years in new[] { 0, 5, 30 })
                    {
                        foreach (int phase in new[] { 1, 2, 3, 4 })
                        {
                            foreach (bool end in new[] { false, true })
                            {
                                yield return new StoryFacts
                                {
                                    Met = met, Beaten = beaten, HouseMet = met / 2 + 1, HouseDown = met, Taken = met / 3, KinName = "Edda", YearsSince = years,
                                    BackAtOnce = met > 3 && years == 0, ParentFell = met > 3 && years == 5, KnewKin = years < 20,
                                    HeirName = "Wren", HouseName = "Duskbane", KeeperFell = end, TrueEnd = end, HasTheirHeirloom = beaten > 0,
                                    Phase = phase, Phases = 4, HealthLeft = years == 0 ? 0.1 : 0.6,
                                };
                            }
                        }
                    }
                }
            }

            yield return StoryFacts.Guest(null);
        }

        // What each boss remembers

        [Test]
        public void The_first_meeting_is_the_old_introduction_and_only_the_first()
        {
            foreach (var boss in BossCatalog.All)
            {
                var family = NewFamily();
                var who = StorySpeakers.Of(boss.Id);
                var first = family.Speak(who, StoryMoment.Meet, StoryFacts.Of(family, boss.Id, family.Bloodline.Current, AtTheBoss(boss.Id)));
                Assert.That(first.Id, Does.EndWith("meet.first"), boss.Name);
                Assert.That(first.Text, Is.EqualTo(EnemyCatalog.Find(boss.EnemyId).Traits.Quote), "the introduction the Codex quotes");

                family.Record(Fell(boss.Id));
                var heir = Next(family);
                var second = family.Speak(who, StoryMoment.Meet, StoryFacts.Of(family, boss.Id, heir, AtTheBoss(boss.Id)));
                Assert.That(second.Id, Does.Not.EndWith("first"), boss.Name);
            }
        }

        [Test]
        public void They_know_who_fell_to_them_whose_child_you_are_and_how_long_ago_it_was()
        {
            var family = NewFamily();
            var founder = family.Bloodline.Current;
            family.Record(Fell(BossId.Hexmother));
            var child = Next(family, p => p.ParentId == founder.Id || p.OtherParentId == founder.Id);

            var facts = StoryFacts.Of(family, BossId.Hexmother, child, AtTheBoss(BossId.Hexmother));
            Assert.That(facts.Taken, Is.EqualTo(1));
            Assert.That(facts.KinName, Is.EqualTo(founder.Name));
            Assert.That(facts.ParentFell, Is.True);
            Assert.That(facts.KnewKin, Is.True);
            Assert.That(facts.HouseMet, Is.EqualTo(2), "the founder and this one");
            Assert.That(facts.Met, Is.EqualTo(1));
            Assert.That(facts.YearsSince, Is.EqualTo(family.Bloodline.Year - founder.DeathYear.Value));

            var elsewhere = StoryFacts.Of(family, BossId.Colossus, child, AtTheBoss(BossId.Colossus));
            Assert.That(elsewhere.Taken, Is.Zero, "the Colossus had nothing to do with it");
            Assert.That(elsewhere.ParentFell, Is.False);
            Assert.That(elsewhere.Met, Is.Zero);
        }

        [Test]
        public void Coming_straight_back_is_noticed_and_later_it_is_only_remembered()
        {
            // A house with grown children waiting: nobody has to come of age before the next one goes.
            var family = NewFamily();
            for (int i = 0; i < 12 && family.Bloodline.Candidates().Count < 3; i++)
            {
                family.Record(Escaped(2));
                Next(family);
            }

            family.Record(Fell(BossId.Galio));
            var heir = Next(family);
            Assert.That(StoryFacts.Of(family, BossId.Galio, heir, AtTheBoss(BossId.Galio)).BackAtOnce, Is.True);

            family.Record(Escaped(2));
            heir = Next(family);
            var facts = StoryFacts.Of(family, BossId.Galio, heir, AtTheBoss(BossId.Galio));
            Assert.That(facts.BackAtOnce, Is.False, "years have passed at home since");
            Assert.That(facts.YearsSince, Is.GreaterThanOrEqualTo(FamilyTuning.YearsPerDescentMin));
            Assert.That(facts.Taken, Is.EqualTo(1));
        }

        [Test]
        public void They_remember_being_beaten_the_heirloom_and_the_floors_above()
        {
            var family = NewFamily();
            family.Record(Escaped(6, BossId.Galio));
            var heir = Next(family);
            var facts = StoryFacts.Of(family, BossId.Galio, heir, AtTheBoss(BossId.Galio));
            Assert.That(facts.Beaten, Is.EqualTo(1));
            Assert.That(facts.HasTheirHeirloom, Is.True);
            Assert.That(facts.BeatenThisRun, Is.False);

            var again = StoryFacts.Of(family, BossId.Galio, heir, AtTheBoss(BossId.Galio, BossId.Galio));
            Assert.That(again.BeatenThisRun, Is.True, "floor 18 after floor 3");
            Assert.That(StoryPicker.Pick(StorySpeaker.Galio, StoryMoment.Meet, again, family.Story).Id, Is.EqualTo("galio.meet.first").Or.EqualTo("galio.meet.night"));
        }

        [Test]
        public void Gabalios_relation_goes_one_way_from_bored_to_cousin()
        {
            var last = GateStanding.Bored;
            for (int met = 0; met < 60; met++)
            {
                var standing = new StoryFacts { Met = met, Beaten = met / 3 }.Standing;
                Assert.That(standing, Is.GreaterThanOrEqualTo(last), "after " + met);
                last = standing;
            }

            Assert.That(last, Is.EqualTo(GateStanding.Honoured));
            Assert.That(new StoryFacts { Met = 2, TrueEnd = true }.Standing, Is.EqualTo(GateStanding.Cousin));

            var open = StoryPicker.Pick(StorySpeaker.Galio, StoryMoment.Meet, new StoryFacts { Met = 30, TrueEnd = true, KeeperFell = true }, new StoryBook());
            Assert.That(open.Id, Is.EqualTo("galio.meet.cousin.first"));
        }

        [Test]
        public void The_First_Keeper_names_whose_move_it_is_in_every_phase()
        {
            var book = new StoryBook();
            for (int phase = 2; phase <= 4; phase++)
            {
                var facts = new StoryFacts { Met = 3, Phase = phase, Phases = 4 };
                Assert.That(StoryPicker.SpeaksAt(StorySpeaker.FirstKeeper, facts), Is.True);
                Assert.That(StoryPicker.Pick(StorySpeaker.FirstKeeper, StoryMoment.Phase, facts, book).Id, Is.EqualTo("keeper.phase." + phase));
            }
        }

        [Test]
        public void The_other_bosses_speak_at_one_turn_of_a_fight()
        {
            foreach (int beaten in new[] { 0, 2 })
            {
                foreach (int phases in new[] { 3, 4 })
                {
                    int spoken = Enumerable.Range(1, phases).Count(p => StoryPicker.SpeaksAt(StorySpeaker.Colossus, new StoryFacts { Beaten = beaten, Phase = p, Phases = phases }));
                    Assert.That(spoken, Is.EqualTo(1), beaten + " beaten, " + phases + " phases");
                }
            }
        }

        [Test]
        public void A_shade_knows_whether_you_are_its_child_its_parent_or_nobody_it_ever_met()
        {
            var family = NewFamily();
            var founder = family.Bloodline.Current;
            family.Record(Fell(BossId.Galio));
            var child = Next(family, p => p.ParentId == founder.Id || p.OtherParentId == founder.Id);

            var facts = StoryFacts.OfShade(family, founder, child);
            Assert.That(facts.ParentFell, Is.True);
            Assert.That(facts.IsTheirChild, Is.False);
            Assert.That(facts.AgeThen, Is.EqualTo(founder.DeathYear.Value - child.BirthYear));
            Assert.That(StoryPicker.Pick(StorySpeaker.Shade, StoryMoment.Meet, facts, new StoryBook()).Id, Does.StartWith("shade.meet.parent"));

            var back = StoryFacts.OfShade(family, child, founder);
            Assert.That(back.IsTheirChild, Is.True);

            var stranger = new StoryFacts { YearsSince = 80 };
            Assert.That(StoryPicker.Pick(StorySpeaker.Shade, StoryMoment.Meet, stranger, new StoryBook()).Id, Is.EqualTo("shade.meet.1").Or.EqualTo("shade.meet.old"));
        }

        [Test]
        public void A_guest_is_nobodys_kin()
        {
            var facts = StoryFacts.Guest(null);
            var line = StoryPicker.Pick(StorySpeaker.Galio, StoryMoment.Meet, facts, new StoryBook());
            Assert.That(line.Id, Does.StartWith("galio.meet.bored"));
        }

        // Repeats

        [Test]
        public void Never_the_same_line_twice_in_a_row_and_a_pool_is_read_to_its_end()
        {
            foreach (var facts in Meetings())
            {
                foreach (var who in StorySpeakers.All)
                {
                    var book = new StoryBook();
                    string last = null;
                    var said = new HashSet<string>();
                    int fitting = WardenLines.All.Count(l => l.Speaker == who && l.Moment == StoryMoment.Meet && l.Fits(facts));
                    for (int i = 0; i < 30; i++)
                    {
                        var line = StoryPicker.Pick(who, StoryMoment.Meet, facts, book);
                        if (fitting > 1) Assert.That(line.Id, Is.Not.EqualTo(last), who + " said it twice in a row");
                        last = line.Id;
                        said.Add(last);
                        book.Say(line);
                    }

                    Assert.That(said.Count, Is.GreaterThanOrEqualTo(Math.Min(4, fitting)), who + " runs out too early: " + string.Join(", ", said));
                }
            }
        }

        [Test]
        public void A_line_for_once_is_said_once()
        {
            var book = new StoryBook();
            var facts = new StoryFacts { Met = 0 };
            for (int i = 0; i < 20; i++) book.Say(StoryPicker.Pick(StorySpeaker.Galio, StoryMoment.Meet, facts, book));
            Assert.That(book.LastSaid("galio.meet.first"), Is.EqualTo(1));
        }

        // Saves and seeds

        [Test]
        public void The_book_survives_a_save_and_starts_again_with_a_new_house()
        {
            var family = NewFamily();
            var said = family.Speak(StorySpeaker.Galio, StoryMoment.Meet, StoryFacts.Of(family, BossId.Galio, family.Bloodline.Current, AtTheBoss(BossId.Galio)));
            family.Speak(StorySpeaker.Galio, StoryMoment.Phase, new StoryFacts { Phase = 2, Phases = 3 });
            family.Record(Fell(BossId.Galio));
            Assert.That(family.Story.Pages, Is.EqualTo(new[] { 1 }));

            var loaded = new Progression(family.ToSaveData());
            Assert.That(loaded.Story.Spoken, Is.EqualTo(2));
            Assert.That(loaded.Story.HasSaid(said.Id), Is.True);
            Assert.That(loaded.Story.Said, Is.EquivalentTo(family.Story.Said));
            Assert.That(loaded.Story.Pages, Is.EqualTo(new[] { 1 }), "loading hands out nothing to a house that has the ledger");

            loaded.StartOver(new SeededRandom(5));
            Assert.That(loaded.Story.Spoken, Is.Zero);
            Assert.That(loaded.Story.Pages, Is.Empty);
        }

        [Test]
        public void An_old_house_is_met_as_an_old_acquaintance_and_handed_the_pages_it_has_earned()
        {
            var family = NewFamily();
            for (int i = 0; i < 6; i++)
            {
                family.Record(i % 2 == 0 ? Fell(BossId.Hexmother) : Escaped(8, BossId.Galio, BossId.Hexmother));
                Next(family);
            }

            var save = family.ToSaveData();
            save.story = null;
            var old = new Progression(save);
            Assert.That(old.Story.Pages.Count, Is.GreaterThanOrEqualTo(6));
            Assert.That(old.Story.Pages, Is.Ordered);
            Assert.That(LedgerPages.Next(LedgerFacts.Of(old), old.Story), Is.Null, "nothing it has earned is held back");
            foreach (int page in old.Story.Pages) Assert.That(old.Codex.HasRead(LedgerPages.Find(page).Key), Is.False, "new in the Codex");

            foreach (var boss in new[] { BossId.Galio, BossId.Hexmother })
            {
                var facts = StoryFacts.Of(old, boss, old.Bloodline.Current, AtTheBoss(boss));
                Assert.That(facts.Met, Is.GreaterThan(0));
                Assert.That(StoryPicker.Pick(StorySpeakers.Of(boss), StoryMoment.Meet, facts, old.Story).Id, Does.Not.EndWith("first"));
            }

            Assert.That(new Progression(old.ToSaveData()).Story.Pages, Is.EqualTo(old.Story.Pages), "and only once");
        }

        [Test]
        public void An_old_house_without_meeting_counts_is_still_known_by_its_dead()
        {
            var family = NewFamily();
            family.Record(Fell(BossId.Galio));
            Next(family);
            var save = family.ToSaveData();
            save.codex.meetings.Clear();
            save.story = null;
            var old = new Progression(save);
            Assert.That(StoryFacts.Of(old, BossId.Galio, old.Bloodline.Current, AtTheBoss(BossId.Galio)).Met, Is.GreaterThan(0));
        }

        [Test]
        public void An_unread_ledger_page_stays_new_when_an_old_familys_codex_counts_as_read()
        {
            var codex = new Codex();
            codex.ReadAll(new[] { "enemy:rat", LedgerPages.Find(3).Key });
            Assert.That(codex.HasRead("enemy:rat"), Is.True);
            Assert.That(codex.HasRead(LedgerPages.Find(3).Key), Is.False);
        }

        [Test]
        public void What_was_said_never_changes_a_seed()
        {
            var quiet = NewFamily(77);
            var chatty = NewFamily(77);
            for (int i = 0; i < 8; i++)
            {
                foreach (var who in StorySpeakers.All)
                {
                    chatty.Speak(who, StoryMoment.Meet, new StoryFacts { Met = i, HeirName = "Wren", KinName = "Edda" });
                    chatty.Speak(who, StoryMoment.Defeat, new StoryFacts { Met = i });
                }

                string Play(Progression family)
                {
                    var heir = family.Bloodline.Current;
                    var run = new Run(RunSetup.ForFamily(family, GameModeId.Bloodline, 1000 + (ulong)i));
                    run.Start();
                    var summary = family.Record(i % 2 == 0 ? Fell(BossId.Galio) : Escaped(5, BossId.Galio));
                    var next = Next(family);
                    return string.Join("|", heir.Name, run.Current.Enemy.Name, run.Current.Enemy.MaxHp, summary.Year, string.Join(";", summary.Chronicle.Select(e => e.Text)), next.Name, family.Bloodline.All.Count);
                }

                Assert.That(Play(chatty), Is.EqualTo(Play(quiet)), "descent " + i);
            }
        }
    }

    /// <summary>The twenty-four pages of the ledger.</summary>
    public sealed class LedgerPageTests
    {
        [Test]
        public void There_are_twenty_four_each_with_a_title_a_place_and_two_to_five_sentences()
        {
            Assert.That(LedgerPages.Count, Is.EqualTo(24));
            Assert.That(LedgerPages.All.Select(p => p.Number), Is.EqualTo(Enumerable.Range(1, 24)));
            Assert.That(LedgerPages.All.Select(p => p.Title).Distinct().Count(), Is.EqualTo(24));
            Assert.That(LedgerPages.All.Select(p => p.Hint).Distinct().Count(), Is.EqualTo(24));
            foreach (var page in LedgerPages.All)
            {
                int sentences = page.Text.Split(new[] { ". " }, StringSplitOptions.None).Length;
                Assert.That(sentences, Is.InRange(2, 5), page.Title);
                Assert.That(page.Text.Length, Is.LessThanOrEqualTo(230), page.Title);
                Assert.That(LedgerPages.Find(page.Number), Is.SameAs(page));
            }

            Assert.That(LedgerPages.Find(0), Is.Null);
            Assert.That(LedgerPages.Find(25), Is.Null);
        }

        [Test]
        public void A_descent_brings_one_page_the_earliest_that_is_due()
        {
            var family = Progression.NewGame(new SeededRandom(21));
            Assert.That(LedgerPages.Next(LedgerFacts.Of(family), family.Story), Is.Null, "a house that has not been down has no page");

            var report = new RunReport { Outcome = RunOutcome.Fallen, Floor = 3, KillerName = "Gatekeeper Gabalio" };
            report.Stats.EnemiesMet.Add("galio");
            var summary = family.Record(report);
            Assert.That(summary.Page.Number, Is.EqualTo(1));
            Assert.That(family.Story.Pages, Is.EqualTo(new[] { 1 }), "the first fall and the first meeting wait their turn");

            for (int expected = 2; expected <= 3; expected++)
            {
                family.Bloodline.Send(family.Bloodline.Candidates()[0]);
                summary = family.Record(new RunReport { Outcome = RunOutcome.Fallen, Floor = 1, KillerName = "Bone Hound" });
                Assert.That(summary.Page.Number, Is.EqualTo(expected));
            }
        }

        [Test]
        public void Other_modes_find_no_pages()
        {
            var family = Progression.NewGame(new SeededRandom(21));
            var summary = family.Record(new RunReport { Mode = GameModeId.DailyDen, Outcome = RunOutcome.Fallen, Floor = 3, DailyDate = 20270101 });
            Assert.That(summary.Page, Is.Null);
            Assert.That(family.Story.Pages, Is.Empty);
        }

        [Test]
        public void Every_page_can_be_found_and_the_last_one_only_after_the_rest()
        {
            var done = new LedgerFacts { Descents = 40, Fallen = 20, Escapes = 9, Weddings = 5, LaidToRest = 4, DeepestFloor = 20, GoldBanked = 20000, GalioBeaten = 9, HexmotherBeaten = 7 };
            foreach (var boss in BossCatalog.All)
            {
                done.Met.Add(boss.Id);
                done.Beaten.Add(boss.Id);
            }

            var book = new StoryBook();
            var order = new List<int>();
            for (var page = LedgerPages.Next(done, book); page != null; page = LedgerPages.Next(done, book))
            {
                book.AddPage(page.Number);
                done.PagesFound = book.Pages.Count;
                order.Add(page.Number);
            }

            Assert.That(order, Is.EqualTo(Enumerable.Range(1, 24)));
            Assert.That(book.AddPage(3), Is.False, "twice");
            Assert.That(book.AddPage(99), Is.False, "no such page");
        }
    }

    /// <summary>One sentence about the last fall, where it matters.</summary>
    public sealed class FamilyEchoTests
    {
        private static Progression AfterAFall(out Heir fallen, string killer = "Gatekeeper Gabalio", int floor = 3)
        {
            var family = Progression.NewGame(new SeededRandom(21));
            fallen = family.Bloodline.Current;
            family.Record(new RunReport { Outcome = RunOutcome.Fallen, Floor = floor, KillerName = killer });
            return family;
        }

        [Test]
        public void The_picker_says_it_beside_the_fallen_ones_child_and_nobody_elses()
        {
            var family = AfterAFall(out var fallen);
            foreach (var person in family.Bloodline.Living)
            {
                string echo = FamilyEcho.ForPicker(family, person);
                bool close = person.ParentId == fallen.Id || person.OtherParentId == fallen.Id;
                Assert.That(echo, close ? Does.Contain(fallen.Name) : Is.Null, person.Name);
            }
        }

        [Test]
        public void A_house_that_lost_no_one_is_told_nothing()
        {
            var family = Progression.NewGame(new SeededRandom(21));
            var founder = family.Bloodline.Current;
            Assert.That(FamilyEcho.ForPicker(family, founder), Is.Null);
            Assert.That(FamilyEcho.AtTheDoor(family, BossId.Galio, founder), Is.Null);
            Assert.That(family.Record(new RunReport { Outcome = RunOutcome.Escaped, Floor = 4 }).Echo, Is.Null);
        }

        [Test]
        public void It_is_said_at_the_door_of_the_boss_who_did_it_and_no_other()
        {
            var family = AfterAFall(out var fallen);
            var heir = family.Bloodline.Candidates()[0];
            Assert.That(FamilyEcho.AtTheDoor(family, BossId.Galio, heir), Does.Contain(fallen.Name));
            Assert.That(FamilyEcho.AtTheDoor(family, BossId.Hexmother, heir), Is.Null);
        }

        [Test]
        public void The_summary_says_when_a_score_is_settled_and_when_it_is_not()
        {
            var family = AfterAFall(out var fallen);
            var heir = family.Bloodline.Candidates()[0];
            family.Bloodline.Send(heir);
            var again = family.Record(new RunReport { Outcome = RunOutcome.Fallen, Floor = 3, KillerName = "Gatekeeper Gabalio" });
            Assert.That(again.Echo, Is.EqualTo(fallen.Name + " stopped at the same door"));

            var other = AfterAFall(out fallen);
            heir = other.Bloodline.Candidates()[0];
            other.Bloodline.Send(heir);
            var won = new RunReport { Outcome = RunOutcome.Escaped, Floor = 4 };
            won.Stats.BossesDefeated.Add(BossId.Galio);
            Assert.That(other.Record(won).Echo, Is.EqualTo($"{fallen.Name} never got past Gatekeeper Gabalio. {heir.Name} did."));
        }

        [Test]
        public void The_chronicle_says_how_the_house_went_on_after_a_fall_and_only_after_a_fall()
        {
            var family = AfterAFall(out var fallen);
            var missed = family.Bloodline.Chronicle.Single(e => e.Kind == ChronicleKind.Missed);
            Assert.That(missed.Text, Does.Contain(fallen.Name));
            Assert.That(missed.PersonId, Is.EqualTo(fallen.Id));

            family.Bloodline.Send(family.Bloodline.Candidates()[0]);
            var home = family.Record(new RunReport { Outcome = RunOutcome.Escaped, Floor = 2 });
            Assert.That(home.Chronicle.Any(e => e.Kind == ChronicleKind.Missed), Is.False);
        }

        [Test]
        public void The_same_person_is_told_the_same_thing_every_time_it_is_asked()
        {
            var family = AfterAFall(out _);
            var heir = family.Bloodline.Candidates()[0];
            Assert.That(FamilyEcho.ForPicker(family, heir), Is.EqualTo(FamilyEcho.ForPicker(family, heir)));
        }

        /// <summary>English writes "the Hexmother" inside a sentence. Turkish has no article to make small, and a name keeps its capital.</summary>
        [Test]
        public void A_warden_keeps_the_capital_of_its_name_in_a_Turkish_sentence()
        {
            try
            {
                Loc.Reset();
                Loc.Register(Locale.LocInventory.Table("tr"));
                Loc.Use("tr");
                foreach (var boss in BossCatalog.All)
                {
                    string line = Loc.Translate(Loc.Format("{kin} never got past {boss}. {heir} did.", ("kin", "Peri"), ("boss", Prose.MidSentence(boss.Name)), ("heir", "Doruk")));
                    Assert.That(line, Does.Contain(Loc.Translate(boss.Name)));
                }
            }
            finally
            {
                Loc.Reset();
            }
        }
    }
}
