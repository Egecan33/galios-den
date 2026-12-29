using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    public sealed class CreditsTests
    {
        private static Progression NewFamily() => Progression.NewGame(new SeededRandom(33));

        private static void Next(Progression family, int seed)
        {
            family.OfferChildren(new SeededRandom((ulong)seed));
            family.ChooseHeir(0);
        }

        /// <summary>A founder who escaped, a second heir who fell to the Hexmother, and a third who still lives.</summary>
        private static Progression ThreeHeirs()
        {
            var family = NewFamily();
            var escape = new RunReport { Outcome = RunOutcome.Escaped, Floor = 6, GoldCarried = 1234 };
            escape.Stats.BossesDefeated.Add(BossId.Galio);
            family.Record(escape);
            Next(family, 4);
            family.Record(new RunReport { Outcome = RunOutcome.Fallen, Floor = 7, GoldCarried = 300, KillerName = "The Hexmother" });
            Next(family, 5);
            return family;
        }

        private static CreditsSection Of(IReadOnlyList<CreditsSection> sections, CreditsSectionKind kind) =>
            sections.FirstOrDefault(s => s.Kind == kind);

        [Test]
        public void Every_role_line_reads_the_author_and_nothing_else_is_credited()
        {
            var sections = Credits.Build(ThreeHeirs(), CreditsKind.Ending);
            var roles = Of(sections, CreditsSectionKind.Roles);
            Assert.That(roles, Is.Not.Null);
            Assert.That(roles.Lines.Select(l => l.Caption), Is.EquivalentTo(new[]
            {
                "Game Design", "Programming", "Art and Animation", "Music, composed by", "Sound", "Writing", "Balance", "Testing",
            }));
            foreach (var line in roles.Lines) Assert.That(line.Text, Is.EqualTo("Egecan Aktan"), line.Caption);
            Assert.That(Of(sections, CreditsSectionKind.Opening).Lines[0].Text, Is.EqualTo("Egecan Aktan"));
            Assert.That(Credits.Author, Is.EqualTo("Egecan Aktan"));

            // Past the personal page, the only other words are thanks, the title and the two required notices.
            var tail = Of(sections, CreditsSectionKind.Thanks).Lines.Concat(Of(sections, CreditsSectionKind.Notices).Lines).Select(l => l.Text).ToArray();
            Assert.That(tail, Is.EqualTo(new[] { "Thank you for playing.", "Gabalio's Den", Credits.FontNotice, "Voices and recorded effects made with ElevenLabs", "Made with Unity" }));
            Assert.That(Credits.FontNotice, Does.Contain("Cinzel").And.Contain("IM Fell English").And.Contain("Inter").And.Contain("SIL Open Font License"));
        }

        [Test]
        public void The_music_line_names_the_credits_song_when_it_is_known()
        {
            var roles = Of(Credits.Build(ThreeHeirs(), CreditsKind.Ending, "The House Remembers"), CreditsSectionKind.Roles);
            var music = roles.Lines.Select(l => l.Caption).ToList().IndexOf("Music, composed by");
            Assert.That(roles.Lines[music + 1].Caption, Is.EqualTo("The credits song"));
            Assert.That(roles.Lines[music + 1].Text, Is.EqualTo("The House Remembers"));
            Assert.That(roles.Lines.Count(l => l.Text == "Egecan Aktan" && l.Caption.StartsWith("Music")), Is.EqualTo(1), "the composer is named once");
            var none = Of(Credits.Build(ThreeHeirs(), CreditsKind.Ending, "  "), CreditsSectionKind.Roles);
            Assert.That(none.Lines.Select(l => l.Caption), Has.No.Member("The credits song"));
        }

        [Test]
        public void The_personal_page_names_this_familys_heirs_and_how_each_ended()
        {
            var family = ThreeHeirs();
            var sections = Credits.Build(family, CreditsKind.Ending);
            var house = Of(sections, CreditsSectionKind.House);
            Assert.That(house.Title, Is.EqualTo("The House of " + family.Bloodline.FamilyName));
            Assert.That(house.Lines[0].Text, Is.EqualTo(family.Bloodline.Founder.Title));

            var heirs = Of(sections, CreditsSectionKind.Heirs);
            var tree = family.Bloodline.All.Where(h => Credits.Descended(h, family.Bloodline)).ToList();
            Assert.That(heirs.Lines.Select(l => l.Text), Is.EqualTo(tree.Select(h => h.Title)));
            Assert.That(heirs.Lines.Count, Is.EqualTo(3), "the siblings who stayed home are not listed");
            Assert.That(heirs.Lines[0].Caption, Does.Contain("Generation 1").And.Contain("escaped from floor 6 with 1,234 gold"));
            Assert.That(heirs.Lines[1].Caption, Does.Contain("Generation 2").And.Contain("fell on floor 7 to The Hexmother"));
            Assert.That(heirs.Lines[2].Caption, Does.Contain("still living"));
        }

        [Test]
        public void Deeds_come_from_the_stats_and_a_line_is_left_out_when_the_save_has_nothing_for_it()
        {
            var fresh = Credits.Build(NewFamily(), CreditsKind.Replay);
            Assert.That(Of(fresh, CreditsSectionKind.Deeds), Is.Null, "nothing done yet, nothing claimed");

            var sections = Credits.Build(ThreeHeirs(), CreditsKind.Replay);
            var deeds = Of(sections, CreditsSectionKind.Deeds);
            Assert.That(deeds.Lines.Any(l => l.Caption == "Felled" && l.Text == BossCatalog.Get(BossId.Galio).Name), Is.True);
            Assert.That(deeds.Lines.Any(l => l.Caption == "Felled" && l.Text == BossCatalog.Get(BossId.Hexmother).Name), Is.False);
            Assert.That(deeds.Lines.Single(l => l.Caption == "Deepest floor").Text, Is.EqualTo("7"));
            Assert.That(deeds.Lines.Single(l => l.Caption == "Gold banked").Text, Is.Not.Empty);
        }

        [Test]
        public void The_ending_says_the_den_goes_deeper_a_replay_does_not_and_a_reprise_is_shorter()
        {
            var family = ThreeHeirs();
            var ending = Credits.Build(family, CreditsKind.Ending);
            var replay = Credits.Build(family, CreditsKind.Replay);
            var reprise = Credits.Build(family, CreditsKind.Reprise);

            Assert.That(Of(ending, CreditsSectionKind.Epilogue).Lines[0].Text, Does.Contain("deeper"));
            Assert.That(Of(replay, CreditsSectionKind.Epilogue), Is.Null);
            Assert.That(Of(reprise, CreditsSectionKind.Epilogue), Is.Not.Null);
            Assert.That(Of(reprise, CreditsSectionKind.Roles), Is.Null);
            Assert.That(Of(reprise, CreditsSectionKind.House), Is.Not.Null);
            Assert.That(reprise.Count, Is.LessThan(ending.Count));
        }

        [Test]
        public void A_very_long_family_names_the_first_heirs_and_counts_the_rest()
        {
            var family = NewFamily();
            for (int i = 0; i < Credits.MaxHeirsListed + 4; i++)
            {
                family.Record(new RunReport { Outcome = RunOutcome.Escaped, Floor = 2, GoldCarried = 10 });
                Next(family, 10 + i);
            }

            var heirs = Of(Credits.Build(family, CreditsKind.Replay), CreditsSectionKind.Heirs);
            Assert.That(heirs.Lines.Count, Is.EqualTo(Credits.MaxHeirsListed + 1));
            Assert.That(heirs.Lines[heirs.Lines.Count - 1].Text, Does.StartWith("and ").And.Contain("more heirs"));
        }

        [Test]
        public void The_first_end_of_the_saga_rolls_the_ending_and_only_once()
        {
            Assert.That(Credits.WhenSagaEnds(sagaEnded: true, creditsSeen: false), Is.EqualTo(CreditsKind.Ending));
            Assert.That(Credits.WhenSagaEnds(sagaEnded: true, creditsSeen: true), Is.Null);
            Assert.That(Credits.WhenSagaEnds(sagaEnded: false, creditsSeen: false), Is.Null);
            Assert.That(Credits.WhenSagaEnds(sagaEnded: false, creditsSeen: true, firstTimeForBoss: true), Is.EqualTo(CreditsKind.Reprise),
                "a later boss's first fall asks for the reprise");

            var family = NewFamily();
            var keeper = new RunReport { Outcome = RunOutcome.Escaped, Floor = 15 };
            keeper.Stats.BossesDefeated.Add(BossId.FirstKeeper);
            var summary = family.Record(keeper);
            Assert.That(Credits.WhenSagaEnds(summary.SagaEnded, family.CreditsSeen), Is.EqualTo(CreditsKind.Ending));
            family.CreditsSeen = true;
            Next(family, 6);
            var again = new RunReport { Outcome = RunOutcome.Escaped, Floor = 15 };
            again.Stats.BossesDefeated.Add(BossId.FirstKeeper);
            Assert.That(Credits.WhenSagaEnds(family.Record(again).SagaEnded, family.CreditsSeen), Is.Null);
        }
    }
}
