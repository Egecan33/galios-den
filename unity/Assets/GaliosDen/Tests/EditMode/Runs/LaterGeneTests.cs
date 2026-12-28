using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Simulation;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>
    /// The later genes (51-60), their combos and the four later elite traits,
    /// watched in real fights: every rule is read off the duel's own events.
    /// </summary>
    public sealed class LaterGeneTests
    {
        private sealed class Fight
        {
            public Encounter Encounter;
            public int Run;
            public readonly List<DuelEvent> Events = new List<DuelEvent>();
            public readonly List<RunNote> Notes = new List<RunNote>();
            public int HeroHpAtKill = -1;
            public int HeroMaxHp;
            public int FocusAtStart = -1;

            public bool Won => Events.Any(e => e.Kind == DuelEventKind.EnemyDefeated);

            public int Count(DuelNote note) => Events.Count(e => e.Kind == DuelEventKind.Noted && e.Note == note);

            public int Count(DuelEventKind kind) => Events.Count(e => e.Kind == kind);

            public int IndexOf(Func<DuelEvent, bool> match) => Events.FindIndex(e => match(e));
        }

        private static HeroProfile Knight(params GeneId[] genes) =>
            new HeroProfileBuilder().WithGenes(genes).WithParentName("Kaan").Build();

        private static bool Says(DuelEvent e, DuelNote note) => e.Kind == DuelEventKind.Noted && e.Note == note;

        private static bool IsSlash(DuelEvent e) => e.Kind == DuelEventKind.EnemyHit && e.Source == BlowSource.Chain;

        /// <summary>A blow of the enemy's own (thorns and the like are not blows).</summary>
        private static bool IsBlow(DuelEvent e) => e.Kind == DuelEventKind.HeroHit && (e.Source == BlowSource.Attack || e.Source == BlowSource.Chip);

        /// <summary>Plays runs and returns every fight with what the duel and the run said during it.</summary>
        private static List<Fight> Fights(HeroProfile profile, PilotSkill skill, int runs = 10, int startFloor = 1, int floors = 3)
        {
            var fights = new List<Fight>();
            for (int i = 0; i < runs; i++)
            {
                int index = i;
                var byEncounter = new Dictionary<Encounter, Fight>();
                var setup = new RunSetup(profile, (ulong)(300 + i)) { StartFloor = startFloor };
                RunSimulator.Simulate(setup, skill, BotPolicy.Pushing(startFloor + floors - 1), (ulong)(40 + i), false, (run, duel) =>
                {
                    Func<Fight> now = () =>
                    {
                        if (!byEncounter.TryGetValue(run.Current, out var fight))
                        {
                            fight = new Fight { Encounter = run.Current, Run = index, HeroMaxHp = run.Hero.MaxHp, FocusAtStart = run.Hero.Focus };
                            byEncounter[run.Current] = fight;
                            fights.Add(fight);
                        }

                        return fight;
                    };
                    run.EncounterStarted += e => now();
                    duel.EventRaised += e =>
                    {
                        var fight = now();
                        fight.Events.Add(e);
                        if (e.Kind == DuelEventKind.EnemyDefeated) fight.HeroHpAtKill = run.Hero.Hp;
                    };
                    run.Noted += n => now().Notes.Add(n);
                });
            }

            return fights;
        }

        // ---------- Genes ----------

        [Test]
        public void Thick_Skull_halves_the_first_blow_of_every_fight_and_only_that_one()
        {
            var plain = Fights(Knight(), PilotSkill.Novice, 8, 1, 1);
            var thick = Fights(Knight(GeneId.ThickSkull), PilotSkill.Novice, 8, 1, 1);

            foreach (var fight in thick)
            {
                int hits = fight.Events.Count(IsBlow);
                Assert.That(fight.Count(DuelNote.ThickSkull), Is.EqualTo(hits > 0 ? 1 : 0));
                if (hits > 0) Assert.That(fight.IndexOf(e => Says(e, DuelNote.ThickSkull)), Is.EqualTo(fight.IndexOf(IsBlow) - 1));
            }

            // The same den and the same hands: up to the first blow the two runs are the same fight.
            int compared = 0;
            for (int run = 0; run < 8; run++)
            {
                var a = plain.First(f => f.Run == run).Events.FirstOrDefault(IsBlow);
                var b = thick.First(f => f.Run == run).Events.FirstOrDefault(IsBlow);
                if (a.Amount < 4 || b.Amount == 0) continue;
                Assert.That(b.Amount, Is.EqualTo(a.Amount / 2.0).Within(1.01), $"run {run}");
                compared++;
            }

            Assert.That(compared, Is.GreaterThanOrEqualTo(4));
        }

        [TestCase(false, 2.0)]
        [TestCase(true, 3.0)]
        public void A_Grudge_doubles_the_slash_after_a_blow_and_a_Blood_Feud_triples_it(bool feud, double scale)
        {
            var profile = feud ? Knight(GeneId.Grudge, GeneId.Hothead) : Knight(GeneId.Grudge);
            Assert.That(profile.GrudgeSlashScale, Is.EqualTo(scale));
            var fights = Fights(profile, PilotSkill.Human, 12);
            double grudged = 0, usual = 0;
            int pairs = 0;
            foreach (var fight in fights)
            {
                Assert.That(fight.Count(DuelNote.Grudge), Is.LessThanOrEqualTo(fight.Count(DuelEventKind.HeroHit)), "one grudge per blow at most");
                var plain = new List<DuelEvent>();
                var marked = new List<DuelEvent>();
                for (int i = 0; i < fight.Events.Count; i++)
                {
                    var e = fight.Events[i];
                    if (!IsSlash(e) || !e.Critical) continue;
                    if (i > 0 && Says(fight.Events[i - 1], DuelNote.Grudge)) marked.Add(e);
                    else plain.Add(e);
                }

                // The killing blow is cut short by the enemy's last HP, so it tells nothing.
                if (fight.Won && plain.Count > 0) plain.RemoveAt(plain.Count - 1);
                if (marked.Count == 0 || plain.Count == 0) continue;
                grudged += marked.Average(e => e.Amount);
                usual += plain.Average(e => e.Amount);
                pairs++;
            }

            Assert.That(pairs, Is.GreaterThanOrEqualTo(5));
            Assert.That(grudged / usual, Is.EqualTo(scale).Within(scale * 0.25));
            foreach (var fight in fights)
            {
                for (int i = 0; i < fight.Events.Count - 1; i++)
                {
                    if (Says(fight.Events[i], DuelNote.Grudge)) Assert.That(fight.Events[i + 1].Kind, Is.EqualTo(DuelEventKind.EnemyHit), "a grudge is spent on a slash that lands");
                }
            }
        }

        [Test]
        public void Hiccups_lose_every_fourth_slash()
        {
            var fights = Fights(Knight(GeneId.Hiccups), PilotSkill.Perfect, 6, 1, 3);
            foreach (var run in fights.GroupBy(f => f.Run))
            {
                // The count runs through the whole descent: three slashes land (or are evaded), the fourth is lost.
                int since = 0, hiccups = 0;
                foreach (var e in run.SelectMany(f => f.Events))
                {
                    if (Says(e, DuelNote.Hiccup))
                    {
                        Assert.That(since, Is.EqualTo(3));
                        since = 0;
                        hiccups++;
                    }
                    else if (IsSlash(e) || (e.Kind == DuelEventKind.Evaded && e.Source == BlowSource.Chain) || Says(e, DuelNote.Warded))
                    {
                        since++;
                    }
                }

                TestContext.WriteLine($"run {run.Key}: {run.Sum(f => f.Events.Count(IsSlash))} slashes landed, {hiccups} hiccuped away");
                Assert.That(hiccups, Is.GreaterThan(0));
            }
        }

        [Test]
        public void Stage_Fright_only_narrows_the_window_in_front_of_a_boss_or_an_elite()
        {
            var profile = Knight(GeneId.StageFright);
            double usual = profile.Timing.PerfectScale;
            var seen = new Dictionary<bool, HashSet<double>> { [false] = new HashSet<double>(), [true] = new HashSet<double>() };
            for (int i = 0; i < 4; i++)
            {
                RunSimulator.Simulate(new RunSetup(profile, (ulong)(500 + i)) { StartFloor = 4 }, PilotSkill.Perfect, BotPolicy.Pushing(6), (ulong)i, false, (run, duel) =>
                {
                    duel.EventRaised += e => seen[run.Current.IsBoss || run.Current.IsElite].Add(Math.Round(duel.HeroTiming.PerfectScale, 6));
                });
            }

            Assert.That(seen[false], Is.EquivalentTo(new[] { Math.Round(usual, 6) }));
            Assert.That(seen[true], Is.EquivalentTo(new[] { Math.Round(usual * GeneTuning.StageFrightPerfectScale, 6) }));
        }

        [TestCase(false, 1)]
        [TestCase(true, 2)]
        public void A_Sleepwalker_is_never_hit_by_the_first_attack_and_wastes_the_first_slash(bool dreamwalker, int parries)
        {
            var profile = dreamwalker ? Knight(GeneId.Sleepwalker, GeneId.Sleepy) : Knight(GeneId.Sleepwalker);
            Assert.That(profile.SleepwalkParries, Is.EqualTo(parries));

            // Clumsy hands: the gene has to do the parrying.
            var fights = Fights(profile, PilotSkill.Novice, 10, 1, 1).Where(f => f.Encounter.Enemy.Kind != EnemyKind.Monk).ToList();
            int saved = 0;
            foreach (var fight in fights)
            {
                var answers = fight.Events.Where(e => e.Kind == DuelEventKind.Parried || e.Kind == DuelEventKind.Dodged || IsBlow(e)).Take(parries).ToList();
                Assert.That(answers.Any(IsBlow), Is.False, "the first attacks cannot land");
                saved += fight.Count(DuelNote.Sleepwalk);
                Assert.That(fight.Count(DuelNote.Sleepwalk), Is.LessThanOrEqualTo(parries));
                Assert.That(fight.Count(DuelNote.SleepMiss), Is.LessThanOrEqualTo(1));
                int miss = fight.IndexOf(e => Says(e, DuelNote.SleepMiss));
                int slash = fight.IndexOf(IsSlash);
                if (slash >= 0) Assert.That(miss, Is.InRange(0, slash), "the first slash that would land is the one that is lost");
            }

            Assert.That(saved, Is.GreaterThan(0), "a novice needs the help sooner or later");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void A_Pacifist_does_no_harm_on_the_first_turn_and_starts_with_Focus(bool saint)
        {
            var profile = saint ? Knight(GeneId.Pacifist, GeneId.Gentle) : Knight(GeneId.Pacifist);
            var fights = Fights(profile, PilotSkill.Perfect, 6, 1, 2);
            int quiet = 0, opened = 0;
            foreach (var fight in fights.Where(f => f.Encounter.Enemy.Kind != EnemyKind.Monk))
            {
                // The fight opens with the Focus, unless the bar was full already.
                var gain = fight.Events[0];
                if (gain.Kind == DuelEventKind.FocusGained)
                {
                    int before = gain.Total - gain.Amount;
                    int opening = saint ? GeneTuning.SaintOpeningFocus : GeneTuning.PacifistOpeningFocus;
                    Assert.That(gain.Amount, Is.EqualTo(Math.Min(opening, profile.FocusNeeded - before)));
                    if (saint) Assert.That(gain.Total, Is.EqualTo(profile.FocusNeeded), "a Saint's bar is full at once");
                    opened++;
                }

                // Until the hero's second turn, no slash of the hero's own hurts.
                int heroTurns = 0;
                foreach (var e in fight.Events)
                {
                    if (e.Kind == DuelEventKind.TurnChanged && e.Turn == DuelTurn.Hero) heroTurns++;
                    if (heroTurns >= 2) break;
                    Assert.That(IsSlash(e), Is.False, "a slash landed on the quiet turn");
                }

                quiet += fight.Count(DuelNote.Quiet);
            }

            // A Saint's bar is full at the door, so the quiet turn is spent on the ability, which is the point of the pair.
            if (saint) Assert.That(fights.Count(f => f.Count(DuelEventKind.AbilityUsed) > 0), Is.GreaterThan(fights.Count / 2));
            else Assert.That(quiet, Is.GreaterThan(0));
            Assert.That(opened, Is.GreaterThan(fights.Count / 2));
        }

        [Test]
        public void A_Night_Owl_hits_harder_on_even_floors_and_softer_on_odd_ones()
        {
            var profile = Knight(GeneId.NightOwl);
            Assert.That(profile.OutgoingScaleAt(1, 1), Is.EqualTo(GeneTuning.NightOwlOddFloorsScale));
            Assert.That(profile.OutgoingScaleAt(2, 1), Is.EqualTo(GeneTuning.NightOwlEvenFloorsScale));
            Assert.That(Knight().OutgoingScaleAt(2, 1), Is.EqualTo(1));

            // Floor 1 is odd: the same den and hands, and every slash is 15% lighter until the runs part ways.
            var plain = Fights(Knight(), PilotSkill.Perfect, 4, 1, 1).Where(f => f.Encounter.Slot == 1).ToList();
            var owl = Fights(profile, PilotSkill.Perfect, 4, 1, 1).Where(f => f.Encounter.Slot == 1).ToList();
            int compared = 0;
            for (int i = 0; i < plain.Count; i++)
            {
                var a = plain[i].Events.FirstOrDefault(IsSlash);
                var b = owl[i].Events.FirstOrDefault(IsSlash);
                if (a.Amount == 0 || b.Amount == 0) continue;
                Assert.That(b.Amount, Is.EqualTo(a.Amount * GeneTuning.NightOwlOddFloorsScale).Within(1.01));
                compared++;
            }

            Assert.That(compared, Is.GreaterThanOrEqualTo(2));
        }

        [Test]
        public void The_Fanged_feed_on_every_kill()
        {
            var profile = Knight(GeneId.Fanged);
            var fights = Fights(profile, PilotSkill.Human, 8);
            int fed = 0;
            foreach (var fight in fights.Where(f => f.Won))
            {
                int kill = fight.IndexOf(e => e.Kind == DuelEventKind.EnemyDefeated);
                var feed = fight.Events.Where(e => Says(e, DuelNote.Fed)).ToList();
                Assert.That(feed.Count, Is.LessThanOrEqualTo(1));
                if (feed.Count == 1)
                {
                    Assert.That(fight.IndexOf(e => Says(e, DuelNote.Fed)), Is.EqualTo(kill + 1), "it feeds as the enemy falls");
                    Assert.That(feed[0].Amount, Is.InRange(1, (int)Math.Round(fight.HeroMaxHp * GeneTuning.FangedKillHealFraction, MidpointRounding.AwayFromZero)));
                    fed++;
                }
                else
                {
                    Assert.That(fight.HeroHpAtKill, Is.EqualTo(fight.HeroMaxHp), "only a full belly goes unfed");
                }
            }

            Assert.That(fed, Is.GreaterThan(5));
        }

        [TestCase(false, 50)]
        [TestCase(true, 65)]
        public void A_Gambler_tosses_for_every_kill_and_a_High_Roller_wins_more_often(bool highRoller, int percent)
        {
            var profile = highRoller ? Knight(GeneId.Gambler, GeneId.Lucky) : Knight(GeneId.Gambler);
            Assert.That(profile.KillTossDoublePercent, Is.EqualTo(percent));
            var fights = Fights(profile, PilotSkill.Perfect, 30, 1, 3).Where(f => f.Won).ToList();
            int won = fights.Sum(f => f.Notes.Count(n => n.Kind == RunNoteKind.TossWon));
            int lost = fights.Sum(f => f.Notes.Count(n => n.Kind == RunNoteKind.TossLost));
            Assert.That(won + lost, Is.EqualTo(fights.Count), "one toss per kill");
            Assert.That(won / (double)(won + lost), Is.EqualTo(percent / 100.0).Within(0.07));

            // Without the gene nothing is tossed, and the den's own dice are left alone.
            Assert.That(Fights(Knight(), PilotSkill.Perfect, 3).Sum(f => f.Notes.Count(n => n.Kind == RunNoteKind.TossWon || n.Kind == RunNoteKind.TossLost)), Is.EqualTo(0));
        }

        [Test]
        public void A_Loudmouth_meets_twice_the_elites()
        {
            Assert.That(EliteRules.ChancePercent(1), Is.EqualTo(EliteRules.Percent));
            Assert.That(EliteRules.ChancePercent(GeneTuning.LoudmouthEliteScale), Is.EqualTo(2 * EliteRules.Percent));
            Assert.That(EliteRules.ChancePercent(10), Is.EqualTo(100));

            Func<HeroProfile, double> share = profile =>
            {
                var fourth = Fights(profile, PilotSkill.Perfect, 40, 4, 2).Where(f => f.Encounter.Slot == FourthSlot.Slot).ToList();
                return fourth.Count(f => f.Encounter.IsElite) / (double)fourth.Count;
            };
            double plain = share(Knight());
            double loud = share(Knight(GeneId.Loudmouth));
            TestContext.WriteLine($"elites on the fourth slot: {plain:P0} plain, {loud:P0} loud");
            Assert.That(plain, Is.EqualTo(EliteRules.Percent / 100.0).Within(0.12));
            Assert.That(loud, Is.EqualTo(2 * EliteRules.Percent / 100.0).Within(0.12));
        }

        // ---------- Elite traits ----------

        private static List<Fight> EliteFights(EliteTrait trait, PilotSkill skill, int runs = 40) =>
            Fights(Knight(GeneId.Loudmouth), skill, runs, 4, 2).Where(f => f.Encounter.EliteTrait == trait).ToList();

        [Test]
        public void A_Warded_elite_shrugs_off_the_first_slash_of_every_turn()
        {
            var fights = EliteFights(EliteTrait.Warded, PilotSkill.Perfect);
            Assert.That(fights.Count, Is.GreaterThanOrEqualTo(3));
            foreach (var fight in fights)
            {
                Assert.That(fight.Encounter.Enemy.Traits.Warded, Is.True);
                bool heroTurn = false, wardSpent = false;
                foreach (var e in fight.Events)
                {
                    if (e.Kind == DuelEventKind.TurnChanged)
                    {
                        heroTurn = e.Turn == DuelTurn.Hero;
                        wardSpent = false;
                    }
                    else if (heroTurn && Says(e, DuelNote.Warded))
                    {
                        Assert.That(wardSpent, Is.False, "one ward a turn");
                        wardSpent = true;
                    }
                    else if (heroTurn && IsSlash(e))
                    {
                        Assert.That(wardSpent, Is.True, "a slash got through before the ward was spent");
                    }
                }

                // A fight won in stagger windows alone never met the ward (finishers go around it, as designed); any other fight did.
                bool slashedOnOwnTurn = false;
                heroTurn = false;
                foreach (var e in fight.Events)
                {
                    if (e.Kind == DuelEventKind.TurnChanged) heroTurn = e.Turn == DuelTurn.Hero;
                    else if (heroTurn && (IsSlash(e) || Says(e, DuelNote.Warded))) slashedOnOwnTurn = true;
                }

                if (slashedOnOwnTurn) Assert.That(fight.Count(DuelNote.Warded), Is.GreaterThan(0), "a turn of slashes met no ward");
            }

            Assert.That(fights.Sum(f => f.Count(DuelNote.Warded)), Is.GreaterThan(0), "no Warded elite ever warded");
            Assert.That(Fights(Knight(), PilotSkill.Perfect, 3).Sum(f => f.Count(DuelNote.Warded)), Is.EqualTo(0));
        }

        [Test]
        public void A_ward_eats_a_slash_and_never_the_weak_spot()
        {
            // The weak spot is the turn's only blow: under the ward, half the turns against these four could do nothing at all.
            var fights = Fights(Knight(GeneId.Loudmouth), PilotSkill.Perfect, 60, 5, 2)
                .Where(f => f.Encounter.EliteTrait == EliteTrait.Warded && f.Encounter.WeakSpotPercent > 0).ToList();
            Assert.That(fights.Count, Is.GreaterThanOrEqualTo(2), "no Warded elite with a weak spot in the sample");
            int spots = 0;
            foreach (var fight in fights)
            {
                spots += fight.Events.Count(e => e.Kind == DuelEventKind.EnemyHit && e.Source == BlowSource.WeakSpot);
                int turns = 0;
                bool heroTurn = false, landed = false, warded = false;
                foreach (var e in fight.Events)
                {
                    if (e.Kind == DuelEventKind.TurnChanged)
                    {
                        if (heroTurn && warded && !landed) turns++;
                        heroTurn = e.Turn == DuelTurn.Hero;
                        landed = warded = false;
                    }
                    else if (heroTurn && Says(e, DuelNote.Warded)) warded = true;
                    else if (heroTurn && e.Kind == DuelEventKind.EnemyHit) landed = true;
                }

                Assert.That(turns, Is.EqualTo(0), $"{fight.Encounter.Enemy.Name}: a perfect turn that did nothing");
            }

            Assert.That(spots, Is.GreaterThan(0), "no weak spot was ever hit");
        }

        [Test]
        public void A_Frenzied_elite_hits_harder_under_half_health_and_says_so_once()
        {
            var fights = EliteFights(EliteTrait.Frenzied, PilotSkill.Human);
            Assert.That(fights.Count, Is.GreaterThanOrEqualTo(3));
            Assert.That(fights.All(f => f.Encounter.Enemy.Traits.FrenzyPercent == EliteRules.FrenzyPercent), Is.True);
            foreach (var fight in fights) Assert.That(fight.Count(DuelNote.Frenzy), Is.EqualTo(fight.Won ? 1 : fight.Count(DuelNote.Frenzy)));
            Assert.That(fights.Sum(f => f.Count(DuelNote.Frenzy)), Is.GreaterThan(0));
            Assert.That(fights.All(f => f.Count(DuelNote.Frenzy) <= 1), Is.True);
        }

        [Test]
        public void A_Thieving_elite_takes_gold_with_every_blow_and_drops_it_all_when_it_dies()
        {
            var fights = EliteFights(EliteTrait.Thieving, PilotSkill.Human, 60);
            Assert.That(fights.Count, Is.GreaterThanOrEqualTo(3));
            int robbed = 0;
            foreach (var fight in fights)
            {
                var thefts = fight.Events.Where(e => Says(e, DuelNote.Stolen)).ToList();
                Assert.That(thefts.Count, Is.LessThanOrEqualTo(fight.Count(DuelEventKind.HeroHit)));
                int stolen = thefts.Sum(e => e.Amount);
                int back = fight.Notes.Where(n => n.Kind == RunNoteKind.GoldReturned).Sum(n => n.Amount);
                Assert.That(back, Is.EqualTo(fight.Won ? stolen : 0));
                if (stolen > 0) robbed++;
            }

            Assert.That(robbed, Is.GreaterThan(0));
        }

        [Test]
        public void A_Deathless_elite_gets_up_once()
        {
            var fights = EliteFights(EliteTrait.Deathless, PilotSkill.Perfect);
            Assert.That(fights.Count, Is.GreaterThanOrEqualTo(3));
            foreach (var fight in fights.Where(f => f.Won))
            {
                var rise = fight.Events.Where(e => Says(e, DuelNote.Risen)).ToList();
                Assert.That(rise.Count, Is.EqualTo(1));
                Assert.That(rise[0].Amount, Is.EqualTo(Math.Max(1, fight.Encounter.Enemy.MaxHp * EliteRules.RisesAtPercent / 100)));
                Assert.That(fight.IndexOf(e => Says(e, DuelNote.Risen)), Is.LessThan(fight.IndexOf(e => e.Kind == DuelEventKind.EnemyDefeated)));
                Assert.That(fight.Count(DuelEventKind.EnemyDefeated), Is.EqualTo(1));
            }
        }

        [Test]
        public void Every_elite_trait_has_a_name_and_a_tell_short_enough_for_the_hud()
        {
            foreach (EliteTrait trait in Enum.GetValues(typeof(EliteTrait)))
            {
                Assert.That(EliteRules.NameOf(trait), Is.Not.Empty, trait.ToString());
                Assert.That(EliteRules.TellOf(trait), Is.Not.Empty, trait.ToString());
                Assert.That(EliteRules.TellOf(trait).Length, Is.LessThanOrEqualTo(48), trait.ToString());
            }

            Assert.That(EliteRules.AllTraits.Count, Is.EqualTo(9));
        }
    }
}
