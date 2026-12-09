using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Simulation;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>The den events inside a run: when a card is dealt, what each choice really does, and how the bots read it.</summary>
    public sealed class DenEventRunTests
    {
        private static HeroProfile Knight(params GeneId[] genes) =>
            new HeroProfileBuilder().WithGenes(genes).WithParentName("Kaan").Build();

        /// <summary>A run with its duel and a pilot, stopped at a forced event after the first fight.</summary>
        private sealed class Den
        {
            public Run Run;
            public Duel Duel;
            public ChallengePilot Pilot;
            public readonly List<DuelEvent> Events = new List<DuelEvent>();
            public readonly List<RunNote> Notes = new List<RunNote>();

            public DenEvent Card => Run.CurrentEvent;

            public Hero Hero => Run.Hero;

            public void Fight()
            {
                int guard = 0;
                while (Run.Phase == RunPhase.Fighting)
                {
                    Assert.That(++guard, Is.LessThan(3000), "the fight never ends");
                    Pilot.Play(Duel.NextChallenge().Challenge);
                    Duel.Complete();
                }
            }

            /// <summary>Walks on until the next fight is over (rooms are played, cards are not expected).</summary>
            public void NextFight()
            {
                Events.Clear();
                Run.NextEncounter();
                if (Run.Phase == RunPhase.EventRoom)
                {
                    var room = Run.OpenRoom();
                    Pilot.Play(room);
                    Run.ResolveRoom(room.Verdicts[0]);
                    Run.NextEncounter();
                }

                Fight();
            }

            /// <summary>Plays the rest of the floor and stops at its gate, or where the hero fell.</summary>
            public void FinishFloor()
            {
                while (!Run.IsOver && Run.Phase != RunPhase.FloorCleared) NextFight();
            }

            /// <summary>Goes a floor down and stops at its card (the event is forced, so every floor has one).</summary>
            public void NextCard()
            {
                FinishFloor();
                Run.Descend();
                Fight();
                Run.NextEncounter();
                Assert.That(Run.Phase, Is.EqualTo(RunPhase.Crossroads));
            }
        }

        private static Den At(DenEventId id, HeroProfile profile = null, ulong seed = 5, int startFloor = 1, PilotSkill? skill = null, Func<int, IReadOnlyList<Heir>> shades = null, Action<Den> before = null)
        {
            var den = new Den { Run = new Run(new RunSetup(profile ?? Knight(), seed) { StartFloor = startFloor, ShadesOn = shades }) };
            den.Duel = new Duel(den.Run);
            den.Pilot = new ChallengePilot(skill ?? PilotSkill.Perfect, new SeededRandom(seed + 100));
            den.Duel.EventRaised += e => den.Events.Add(e);
            den.Run.Noted += n => den.Notes.Add(n);
            den.Run.ForceEvent(id);
            den.Run.Start();
            den.Fight();
            Assert.That(den.Run.Phase, Is.EqualTo(RunPhase.EnemyDefeated));
            before?.Invoke(den);
            den.Run.NextEncounter();
            Assert.That(den.Run.Phase, Is.EqualTo(RunPhase.Crossroads));
            Assert.That(den.Card.Id, Is.EqualTo(id));
            return den;
        }

        private static int Share(int of, int percent) => Math.Max(1, (int)Math.Round(of * percent / 100.0, MidpointRounding.AwayFromZero));

        // ---------- When a card is dealt ----------

        [Test]
        public void A_card_comes_after_the_first_fight_and_does_not_use_a_slot()
        {
            var den = At(DenEventId.TitheBowl);
            Assert.That(den.Run.Slot, Is.EqualTo(1));
            Assert.That(den.Run.EventsMet, Is.EqualTo(1));
            Assert.That(den.Card.Result, Is.Null);
            Assert.Throws<InvalidOperationException>(() => den.Run.NextEncounter());
            Assert.Throws<ArgumentOutOfRangeException>(() => den.Run.Choose(7));

            var result = den.Run.Choose(2);
            Assert.That(den.Run.Phase, Is.EqualTo(RunPhase.RoomCleared));
            Assert.That(den.Card.Result, Is.SameAs(result));
            Assert.That(result.Text, Is.Not.Empty);
            Assert.Throws<InvalidOperationException>(() => den.Run.Choose(0));

            den.NextFight();
            Assert.That(den.Run.Current.Slot, Is.EqualTo(2), "the floor keeps its five slots");
            Assert.That(den.Run.EventsMet, Is.EqualTo(1), "one card a floor");
        }

        private static List<string> EventsOf(ulong seed, PilotSkill skill, Func<DenEvent, int> choose, GameModeId mode = GameModeId.Bloodline, HeroProfile profile = null, ulong hands = 0)
        {
            var seen = new List<string>();
            var run = new Run(new RunSetup(profile ?? Knight(), seed, mode));
            var duel = new Duel(run);
            var pilot = new ChallengePilot(skill, new SeededRandom(seed + hands));
            run.EventOffered += card => seen.Add(card.Floor + ":" + card.Id);
            run.Start();
            while (!run.IsOver && run.Floor <= 9 && run.Stats.Kills < 60)
            {
                switch (run.Phase)
                {
                    case RunPhase.Fighting:
                        pilot.Play(duel.NextChallenge().Challenge);
                        duel.Complete();
                        break;
                    case RunPhase.EventRoom:
                        var room = run.OpenRoom();
                        pilot.Play(room);
                        run.ResolveRoom(room.Verdicts[0]);
                        break;
                    case RunPhase.Crossroads:
                        run.Choose(choose(run.CurrentEvent));
                        break;
                    case RunPhase.FloorCleared:
                        run.Descend();
                        break;
                    default:
                        run.NextEncounter();
                        break;
                }
            }

            return seen;
        }

        private static int First(DenEvent card) => Enumerable.Range(0, card.Options.Count).First(i => card.Options[i].Available);

        private static int Last(DenEvent card) => Enumerable.Range(0, card.Options.Count).Last(i => card.Options[i].Available);

        [Test]
        public void The_same_seed_deals_the_same_cards_whoever_plays_and_whatever_they_choose()
        {
            int compared = 0;
            for (ulong seed = 20; seed < 32; seed++)
            {
                var bold = EventsOf(seed, PilotSkill.Perfect, First);
                var meek = EventsOf(seed, PilotSkill.Perfect, Last, GameModeId.Bloodline, null, 999);
                var human = EventsOf(seed, PilotSkill.Human, Last);
                int shared = Math.Min(bold.Count, meek.Count);
                Assert.That(bold.Take(shared), Is.EqualTo(meek.Take(shared)), $"seed {seed}");
                Assert.That(human, Is.EqualTo(bold.Take(human.Count)), $"seed {seed}, human hands");
                compared += shared;
                foreach (var entry in bold) Assert.That(int.Parse(entry.Split(':')[0]), Is.GreaterThanOrEqualTo(DenEventTuning.FirstFloor));
            }

            Assert.That(compared, Is.GreaterThan(20));
        }

        [TestCase(GameModeId.Classic)]
        [TestCase(GameModeId.BossRush)]
        [TestCase(GameModeId.Gauntlet)]
        public void Modes_without_events_deal_no_cards(GameModeId mode)
        {
            Assert.That(ModeCatalog.RulesFor(mode).HasEvents, Is.False);
            for (ulong seed = 1; seed <= 4; seed++) Assert.That(EventsOf(seed, PilotSkill.Perfect, First, mode), Is.Empty);
        }

        [Test]
        public void The_Daily_Den_has_events_and_No_Rest_has_none()
        {
            Assert.That(ModeCatalog.RulesFor(GameModeId.DailyDen).HasEvents, Is.True);
            Assert.That(Enumerable.Range(1, 6).Sum(s => EventsOf((ulong)s, PilotSkill.Perfect, Last, GameModeId.DailyDen).Count), Is.GreaterThan(6));

            var cursed = new HeroProfileBuilder().WithCurses(CurseId.NoRest).Build();
            Assert.That(cursed.NoEvents, Is.True);
            for (ulong seed = 1; seed <= 4; seed++) Assert.That(EventsOf(seed, PilotSkill.Perfect, First, GameModeId.Bloodline, cursed), Is.Empty);
        }

        // ---------- What the choices do ----------

        [Test]
        public void Every_choice_states_its_stakes_and_at_least_one_can_always_be_taken()
        {
            foreach (DenEventId id in Enum.GetValues(typeof(DenEventId)))
            {
                var den = At(id);
                Assert.That(den.Card.Story.Count, Is.EqualTo(den.Card.Info.Story.Count));
                foreach (var line in den.Card.Story) Assert.That(line, Does.Not.Contain("{"), line);
                Assert.That(den.Card.Options.Any(o => o.Available), Is.True, id.ToString());
                foreach (var option in den.Card.Options)
                {
                    Assert.That(option.Stakes, Is.Not.Empty, option.Label);
                    Assert.That(option.Stakes.Length, Is.LessThanOrEqualTo(150), option.Stakes);
                    if (option.Info.IsRisky)
                    {
                        Assert.That(option.Stakes, Does.Contain(option.Info.Odds + "%"));
                        Assert.That(option.Stakes, Does.Contain(100 - option.Info.Odds + "%"));
                    }

                    if (!option.Available) Assert.Throws<InvalidOperationException>(() => den.Run.Choose(den.Card.Options.ToList().IndexOf(option)));
                }
            }
        }

        [Test]
        public void The_Shut_Gate_pays_double_and_leaves_only_the_stairs()
        {
            var den = At(DenEventId.ShutGate, null, 5, 2);
            Assert.That(den.Run.EventGateShut, Is.False);
            den.Run.Choose(0);
            Assert.That(den.Run.EventGateShut, Is.True);
            Assert.That(den.Run.FloorGoldScale, Is.EqualTo(2));
            den.FinishFloor();
            Assert.That(den.Run.Phase, Is.EqualTo(RunPhase.FloorCleared));
            Assert.That(den.Run.CanEscape, Is.False);
            Assert.Throws<InvalidOperationException>(() => den.Run.Escape());

            den.Run.Descend();
            Assert.That(den.Run.EventGateShut, Is.False);
            Assert.That(den.Run.FloorGoldScale, Is.EqualTo(1), "the bonus was the floor's");

            var open = At(DenEventId.ShutGate, null, 5, 2);
            open.Run.Choose(1);
            open.FinishFloor();
            Assert.That(open.Run.CanEscape, Is.True);
        }

        [Test]
        public void The_Carved_Hall_pays_a_kept_vow_and_takes_blood_for_a_broken_one()
        {
            int kept = 0, broken = 0;
            for (ulong seed = 1; seed <= 28; seed++)
            {
                var den = At(DenEventId.CarvedHall, null, seed, 1, seed % 2 == 0 ? PilotSkill.Perfect : PilotSkill.Human);
                var vow = den.Card.Vow;
                Assert.That(vow.Deeds.Count, Is.EqualTo(DenEventTuning.VowDeeds));
                Assert.That(vow.Deeds.Distinct().Count(), Is.EqualTo(DenEventTuning.VowDeeds));
                Assert.That(den.Card.Options[0].Stakes, Does.Contain(vow.Line));
                Assert.That(den.Run.Vow, Is.Null, "nothing is sworn yet");

                den.Run.Choose(0);
                Assert.That(den.Run.Vow, Is.SameAs(vow));
                int potions = den.Hero.HealthPotions;
                den.Notes.Clear();
                den.FinishFloor();
                if (den.Run.IsOver) continue;

                Assert.That(den.Run.Vow, Is.Null, "a vow is the floor's");
                var end = den.Notes.Where(n => n.Kind == RunNoteKind.VowKept || n.Kind == RunNoteKind.VowBroken).ToList();
                Assert.That(end.Count, Is.EqualTo(1));
                if (end[0].Kind == RunNoteKind.VowKept)
                {
                    kept++;
                    Assert.That(den.Notes.Count(n => n.Kind == RunNoteKind.VowStep), Is.EqualTo(DenEventTuning.VowDeeds - 1));
                    Assert.That(end[0].Amount, Is.GreaterThanOrEqualTo(DenEventTuning.Gold(DenEventTuning.VowGoldPerFloor, 1)));
                }
                else
                {
                    broken++;
                    Assert.That(den.Notes.Count(n => n.Kind == RunNoteKind.VowStep), Is.LessThan(DenEventTuning.VowDeeds));
                    Assert.That(end[0].Amount, Is.LessThanOrEqualTo(Share(den.Hero.MaxHp, DenEventTuning.VowBrokenHurtPercent)));
                    Assert.That(den.Hero.IsDead, Is.False, "the statues never take the last HP");
                }
            }

            TestContext.WriteLine($"vows: {kept} kept, {broken} broken");
            Assert.That(kept, Is.GreaterThan(0));
            Assert.That(broken, Is.GreaterThan(0));
        }

        [Test]
        public void The_Carved_Halls_eyes_pay_now_and_make_the_floor_hit_harder()
        {
            var den = At(DenEventId.CarvedHall);
            int gold = den.Run.Gold;
            var result = den.Run.Choose(1);
            Assert.That(den.Run.Gold - gold, Is.EqualTo(DenEventTuning.Gold(15, 1)));
            Assert.That(result.Gold, Is.EqualTo(DenEventTuning.Gold(15, 1)));
            Assert.That(den.Run.FloorDamageScale, Is.EqualTo(1.15).Within(1e-9));
            Assert.That(den.Run.Vow, Is.Null);
            den.FinishFloor();
            den.Run.Descend();
            Assert.That(den.Run.FloorDamageScale, Is.EqualTo(1));
        }

        [Test]
        public void The_Ledgers_hard_line_pays_an_untouched_fight()
        {
            var den = At(DenEventId.OpenLedger);
            den.Run.Choose(0);
            Assert.That(den.Run.Trial, Is.EqualTo(DenTrialKind.Untouched));
            int gold = den.Run.Gold, rage = den.Hero.RagePotions;
            den.NextFight();
            Assert.That(den.Run.Trial, Is.Null, "the line is for one fight");
            var note = den.Notes.Single(n => n.Kind == RunNoteKind.TrialWon || n.Kind == RunNoteKind.TrialLost);
            bool untouched = !den.Events.Any(e => e.Kind == DuelEventKind.HeroHit);
            Assert.That(note.Kind, Is.EqualTo(untouched ? RunNoteKind.TrialWon : RunNoteKind.TrialLost));
            Assert.That(untouched, Is.True, "a perfect pilot is not touched");
            Assert.That(note.Amount, Is.EqualTo(DenEventTuning.Gold(DenEventTuning.UntouchedGoldPerFloor, den.Run.Floor)));
            Assert.That(den.Hero.RagePotions, Is.EqualTo(rage + DenEventTuning.UntouchedRagePotions));
            Assert.That(den.Run.Gold, Is.GreaterThanOrEqualTo(gold + note.Amount));
        }

        [Test]
        public void The_Ledgers_easy_line_counts_perfects_and_a_novice_loses_the_hard_one()
        {
            var den = At(DenEventId.OpenLedger);
            den.Run.Choose(1);
            int before = den.Run.Stats.Perfects;
            den.NextFight();
            var note = den.Notes.Single(n => n.Kind == RunNoteKind.TrialWon || n.Kind == RunNoteKind.TrialLost);
            Assert.That(note.Kind, Is.EqualTo(den.Run.Stats.Perfects - before >= DenEventTuning.TrialPerfects ? RunNoteKind.TrialWon : RunNoteKind.TrialLost));
            if (note.Kind == RunNoteKind.TrialWon) Assert.That(note.Amount, Is.EqualTo(DenEventTuning.Gold(DenEventTuning.PerfectsGoldPerFloor, den.Run.Floor)));

            int lost = 0;
            for (ulong seed = 1; seed <= 6; seed++)
            {
                var clumsy = At(DenEventId.OpenLedger, null, seed, 1, PilotSkill.Perfect);
                clumsy.Run.Choose(0);
                clumsy.Pilot = new ChallengePilot(PilotSkill.Novice, new SeededRandom(seed));
                int gold = clumsy.Run.Gold;
                clumsy.NextFight();
                if (clumsy.Run.IsOver || !clumsy.Notes.Any(n => n.Kind == RunNoteKind.TrialLost)) continue;
                lost++;
                Assert.That(clumsy.Events.Any(e => e.Kind == DuelEventKind.HeroHit), Is.True);
                Assert.That(clumsy.Notes.Any(n => n.Kind == RunNoteKind.TrialWon), Is.False);
            }

            Assert.That(lost, Is.GreaterThan(0));
        }

        [Test]
        public void Shutting_the_Ledger_costs_a_tenth_of_the_purse()
        {
            var den = At(DenEventId.OpenLedger);
            while (den.Run.Gold < 20)
            {
                den.Run.Choose(1);
                den.NextCard();
            }

            int gold = den.Run.Gold, before = den.Run.EventGold;
            var result = den.Run.Choose(2);
            int fine = (int)Math.Round(gold * 0.1, MidpointRounding.AwayFromZero);
            Assert.That(den.Run.Gold, Is.EqualTo(gold - fine));
            Assert.That(result.Gold, Is.EqualTo(-fine));
            Assert.That(den.Run.EventGold, Is.EqualTo(before - fine));
        }

        [Test]
        public void A_bound_shade_opens_the_next_three_fights()
        {
            var den = At(DenEventId.LingeringShade);
            string trophy = den.Run.TrophyName;
            Assert.That(trophy, Is.Not.Empty);
            Assert.That(den.Card.Story[1], Does.Contain(trophy));
            Assert.That(den.Card.Options[1].Available, Is.False, "25 gold a floor is more than one kill pays");
            Assert.That(den.Card.Options[1].Locked, Is.EqualTo("Not enough gold"));

            int hp = den.Hero.Hp;
            var result = den.Run.Choose(0);
            Assert.That(hp - den.Hero.Hp, Is.EqualTo(Share(den.Hero.MaxHp, 12)));
            Assert.That(result.Hp, Is.EqualTo(den.Hero.Hp - hp));
            Assert.That(den.Run.ShadeStrikesLeft, Is.EqualTo(3));

            int struck = 0;
            while (struck < 3 && !den.Run.IsOver && den.Run.Phase != RunPhase.FloorCleared)
            {
                int left = den.Run.ShadeStrikesLeft;
                den.NextFight();
                var blows = den.Events.Where(e => e.Kind == DuelEventKind.EnemyHit && e.Source == BlowSource.Shade).ToList();
                if (den.Run.ShadeStrikesLeft == left) continue;
                struck++;
                Assert.That(blows.Count, Is.EqualTo(1));
                Assert.That(den.Events.FindIndex(e => e.Source == BlowSource.Shade), Is.LessThan(den.Events.FindIndex(e => e.Kind == DuelEventKind.ComboStarted)), "it strikes before the first exchange");
            }

            Assert.That(struck, Is.EqualTo(3));
            Assert.That(den.Run.ShadeStrikesLeft, Is.EqualTo(0));
        }

        [Test]
        public void Laying_the_shade_to_rest_heals_and_gives_the_next_fight_Focus()
        {
            var den = At(DenEventId.LingeringShade, null, 5, 1, PilotSkill.Human);
            den.Hero.TakeDamage(30);
            int hp = den.Hero.Hp;
            den.Run.Choose(2);
            Assert.That(den.Hero.Hp - hp, Is.EqualTo(Share(den.Hero.MaxHp, 10)));
            Assert.That(den.Run.ShadeStrikesLeft, Is.EqualTo(0));
            den.Run.NextEncounter();
            Assert.That(den.Run.Phase, Is.EqualTo(RunPhase.Fighting));
            Assert.That(den.Hero.Focus, Is.EqualTo(Math.Min(den.Hero.FocusNeeded, den.Run.Profile.StartingFocus + 2)));
            den.Fight();
            den.Run.NextEncounter();
            if (den.Run.Phase == RunPhase.Fighting) Assert.That(den.Hero.Focus, Is.EqualTo(den.Run.Profile.StartingFocus), "the gift was for one fight");
        }

        [Test]
        public void A_Rank_Deeper_makes_the_floor_meaner_and_richer()
        {
            // Started deep, so one kill fills the purse enough to throw.
            var plain = At(DenEventId.RankDeeper, null, 11, 5);
            var deep = At(DenEventId.RankDeeper, null, 11, 5);
            int purse = plain.Run.Gold;
            plain.Run.Choose(2);
            Assert.That(plain.Run.Gold, Is.EqualTo(purse - Math.Max(DenEventTuning.ShareMinGold, (int)Math.Round(purse * 0.2, MidpointRounding.AwayFromZero))));
            Assert.That(plain.Run.FloorHpScale, Is.EqualTo(1));

            deep.Run.Choose(0);
            Assert.That(deep.Run.FloorHpScale, Is.EqualTo(1.3).Within(1e-9));
            Assert.That(deep.Run.FloorDamageScale, Is.EqualTo(1.15).Within(1e-9));
            Assert.That(deep.Run.FloorGoldScale, Is.EqualTo(1.75).Within(1e-9));

            // The same den up to here, so the next enemy is the same one, only bigger.
            plain.Run.NextEncounter();
            deep.Run.NextEncounter();
            if (plain.Run.Phase == RunPhase.Fighting && deep.Run.Phase == RunPhase.Fighting)
            {
                Assert.That(deep.Run.Current.Enemy.Definition.Id, Is.EqualTo(plain.Run.Current.Enemy.Definition.Id));
                Assert.That(deep.Run.Current.Enemy.MaxHp, Is.EqualTo(plain.Run.Current.Enemy.MaxHp * 1.3).Within(1.5));
            }

            int quiet = 0, heard = 0;
            for (ulong seed = 1; seed <= 30; seed++)
            {
                var den = At(DenEventId.RankDeeper, null, seed);
                var result = den.Run.Choose(1);
                Assert.That(result.Risky, Is.True);
                Assert.That(den.Run.FloorGoldScale, Is.EqualTo(1), "going quiet never pays");
                Assert.That(den.Run.FloorHpScale, Is.EqualTo(result.Won ? 1 : 1.3).Within(1e-9));
                Assert.That(result.Text, Is.EqualTo(result.Won ? den.Card.Info.Choices[1].WonText : den.Card.Info.Choices[1].LostText));
                if (result.Won) quiet++;
                else heard++;
            }

            Assert.That(quiet, Is.InRange(11, 25), "60% of 30");
            Assert.That(heard, Is.GreaterThan(4));
        }

        [Test]
        public void The_Buckled_Pack_gives_what_it_says_and_names_the_kin_who_fell_here()
        {
            var flask = At(DenEventId.BuckledPack);
            Assert.That(flask.Card.Story[1], Is.EqualTo("Some delver never came back for it."));
            int potions = flask.Hero.HealthPotions;
            var took = flask.Run.Choose(0);
            Assert.That(flask.Hero.HealthPotions, Is.EqualTo(potions + 1));
            Assert.That(took.HealthPotions, Is.EqualTo(1));
            Assert.That(took.Changes, Is.EqualTo(new[] { "a health potion" }));

            var purse = At(DenEventId.BuckledPack, null, 5, 3);
            int gold = purse.Run.Gold;
            purse.Run.Choose(1);
            Assert.That(purse.Run.Gold, Is.EqualTo(gold + DenEventTuning.Gold(30, 3)));

            var ancestor = HeirGenerator.Founder(7, new SeededRandom(7));
            var kin = At(DenEventId.BuckledPack, null, 5, 3, null, f => new[] { ancestor });
            Assert.That(kin.Card.Story[1], Does.Contain(ancestor.Title));

            int sprung = 0, emptied = 0;
            for (ulong seed = 1; seed <= 24; seed++)
            {
                var den = At(DenEventId.BuckledPack, null, seed);
                int hp = den.Hero.Hp, before = den.Run.Gold, health = den.Hero.HealthPotions, rage = den.Hero.RagePotions;
                var result = den.Run.Choose(2);
                if (result.Won)
                {
                    emptied++;
                    Assert.That(den.Hero.HealthPotions, Is.EqualTo(health + 1));
                    Assert.That(den.Hero.RagePotions, Is.EqualTo(rage + 1));
                    Assert.That(den.Run.Gold, Is.EqualTo(before + DenEventTuning.Gold(30, 1)));
                    Assert.That(den.Hero.Hp, Is.EqualTo(hp));
                }
                else
                {
                    sprung++;
                    Assert.That(den.Hero.Hp, Is.EqualTo(hp - Math.Min(hp - 1, Share(den.Hero.MaxHp, 15))));
                    Assert.That(den.Run.Gold, Is.EqualTo(before));
                }
            }

            Assert.That(emptied, Is.InRange(6, 18));
            Assert.That(sprung, Is.InRange(6, 18));
        }

        [Test]
        public void The_Quenching_Trough_trades_blood_for_an_edge()
        {
            var den = At(DenEventId.QuenchingTrough);
            int hp = den.Hero.Hp, attack = den.Hero.AttackBonus;
            den.Run.Choose(0);
            Assert.That(den.Hero.AttackBonus, Is.EqualTo(attack + 4));
            Assert.That(den.Hero.Hp, Is.EqualTo(hp - Share(den.Hero.MaxHp, 15)));

            // Blood that is not there cannot be spent: the choice is locked, and says why.
            var hurt = At(DenEventId.QuenchingTrough, null, 5, 1, null, null, d => d.Hero.TakeDamage(d.Hero.Hp - 5));
            Assert.That(hurt.Card.Options[0].Available, Is.False);
            Assert.That(hurt.Card.Options[0].Locked, Is.EqualTo("Too hurt for this"));
            Assert.That(hurt.Card.Options[2].Available, Is.True);

            for (ulong seed = 1; seed <= 12; seed++)
            {
                var drink = At(DenEventId.QuenchingTrough, null, seed, 1, PilotSkill.Human);
                drink.Hero.TakeDamage(Math.Min(drink.Hero.Hp - 2, 50));
                int before = drink.Hero.Hp;
                var result = drink.Run.Choose(1);
                if (result.Won) Assert.That(drink.Hero.Hp - before, Is.EqualTo(Math.Min(drink.Hero.MaxHp - before, Share(drink.Hero.MaxHp, 30))));
                else Assert.That(before - drink.Hero.Hp, Is.EqualTo(Math.Min(before - 1, Share(drink.Hero.MaxHp, 10))));
                Assert.That(drink.Hero.IsDead, Is.False, "an event never kills");
            }
        }

        [Test]
        public void The_Hooded_Trader_sells_at_a_price_a_Silver_Tongue_haggles_down()
        {
            var poor = At(DenEventId.HoodedTrader);
            Assert.That(poor.Run.Gold, Is.LessThan(40));
            Assert.That(poor.Card.Options[0].Available, Is.False);

            var den = At(DenEventId.HoodedTrader, null, 5, 4);
            Assert.That(den.Card.Options[0].Stakes, Does.StartWith("Pay 160 gold"));
            var smooth = At(DenEventId.HoodedTrader, Knight(GeneId.SilverTongue), 5, 4);
            Assert.That(smooth.Card.Options[0].Stakes, Does.StartWith("Pay 120 gold"));

            // Walk past the trader until the purse can pay, then buy.
            var buyer = At(DenEventId.HoodedTrader);
            while (!buyer.Card.Options[0].Available)
            {
                Assert.That(buyer.Run.Floor, Is.LessThan(8), "the purse never caught up with the price");
                buyer.Run.Choose(2);
                buyer.NextCard();
            }

            int gold = buyer.Run.Gold, health = buyer.Hero.HealthPotions, rage = buyer.Hero.RagePotions;
            var bought = buyer.Run.Choose(0);
            Assert.That(buyer.Run.Gold, Is.EqualTo(gold - 40 * buyer.Run.Floor));
            Assert.That(bought.HealthPotions + bought.RagePotions, Is.EqualTo(2));
            Assert.That(buyer.Hero.HealthPotions, Is.EqualTo(health + 1));
            Assert.That(buyer.Hero.RagePotions, Is.EqualTo(rage + 1));
        }

        [Test]
        public void The_Whispering_Idol_stays_with_the_run()
        {
            var den = At(DenEventId.WhisperingIdol);
            den.Run.Choose(0);
            Assert.That(den.Run.FloorDamageScale, Is.EqualTo(1.1).Within(1e-9));
            Assert.That(den.Run.FloorGoldScale, Is.EqualTo(1.3).Within(1e-9));
            den.FinishFloor();
            den.Run.Descend();
            Assert.That(den.Run.FloorDamageScale, Is.EqualTo(1.1).Within(1e-9), "it is still in the pack");
            Assert.That(den.Run.FloorGoldScale, Is.EqualTo(1.3).Within(1e-9));
        }

        [Test]
        public void The_Tithe_Bowl_heals_for_gold_or_pays_for_blood()
        {
            var den = At(DenEventId.TitheBowl, null, 5, 5, PilotSkill.Human);
            den.Hero.TakeDamage(60);
            int hp = den.Hero.Hp, gold = den.Run.Gold;
            den.Run.Choose(0);
            Assert.That(den.Run.Gold, Is.EqualTo(gold - Math.Max(DenEventTuning.ShareMinGold, (int)Math.Round(gold * 0.15, MidpointRounding.AwayFromZero))));
            Assert.That(den.Hero.Hp - hp, Is.EqualTo(Math.Min(den.Hero.MaxHp - hp, Share(den.Hero.MaxHp, 35))));

            var taker = At(DenEventId.TitheBowl);
            hp = taker.Hero.Hp;
            gold = taker.Run.Gold;
            var result = taker.Run.Choose(1);
            Assert.That(taker.Run.Gold, Is.EqualTo(gold + DenEventTuning.Gold(DenEventTuning.BowlGoldPerFloor, 1)));
            Assert.That(taker.Hero.Hp, Is.EqualTo(hp - Share(taker.Hero.MaxHp, DenEventTuning.BowlHurtPercent)));
            Assert.That(result.Changes, Is.EqualTo(new[] { "+" + DenEventTuning.Gold(DenEventTuning.BowlGoldPerFloor, 1) + " gold", "-" + Share(taker.Hero.MaxHp, DenEventTuning.BowlHurtPercent) + " HP" }));
        }

        [Test]
        public void A_share_of_the_purse_is_never_a_free_price()
        {
            // Floor 1 after one kill: some purses are too thin for the bowl's least tithe.
            int least = DenEventTuning.ShareMinGold;
            Den poor = null;
            for (ulong seed = 1; seed < 400 && poor == null; seed++)
            {
                var den = At(DenEventId.TitheBowl, null, seed);
                if (den.Run.Gold < least) poor = den;
            }

            Assert.That(poor, Is.Not.Null, "no seed's first kill pays less than the least tithe");
            Assert.That(poor.Card.Options[0].Available, Is.False);
            Assert.That(poor.Card.Options[0].Locked, Is.EqualTo(poor.Run.Gold == 0 ? "You carry no gold" : "Not enough gold"));
            Assert.Throws<InvalidOperationException>(() => poor.Run.Choose(0));

            // A purse that covers the least but whose share is smaller pays the least, and the card says so.
            Den thin = null;
            for (ulong seed = 1; seed < 400 && thin == null; seed++)
            {
                var den = At(DenEventId.TitheBowl, null, seed, 5);
                if (den.Run.Gold >= least && den.Run.Gold * 15 / 100 < least) thin = den;
            }

            Assert.That(thin, Is.Not.Null, "no seed pays between the least tithe and a full share");
            Assert.That(thin.Card.Options[0].Stakes, Does.StartWith("Pay " + least + " gold: heal "));
            int gold = thin.Run.Gold;
            thin.Hero.TakeDamage(30);
            var result = thin.Run.Choose(0);
            Assert.That(thin.Run.Gold, Is.EqualTo(gold - least));
            Assert.That(result.Gold, Is.EqualTo(-least));
        }

        // ---------- The heir's own rules ----------

        [Test]
        public void A_Magpie_takes_no_potions_and_a_Teetotaler_trades_the_rage_potion()
        {
            var magpie = At(DenEventId.BuckledPack, Knight(GeneId.Magpie));
            int potions = magpie.Hero.HealthPotions;
            var none = magpie.Run.Choose(0);
            Assert.That(magpie.Hero.HealthPotions, Is.EqualTo(potions));
            Assert.That(none.Changes, Is.EqualTo(new[] { "no potion (Magpie)" }));

            var trader = At(DenEventId.HoodedTrader, Knight(GeneId.Magpie), 5, 4);
            Assert.That(trader.Card.Options[0].Available, Is.False);
            Assert.That(trader.Card.Options[0].Locked, Is.EqualTo(trader.Run.Gold < 160 ? "Not enough gold" : "A Magpie takes no potions"));

            for (ulong seed = 1; seed <= 20; seed++)
            {
                var sober = At(DenEventId.BuckledPack, Knight(GeneId.Teetotaler), seed);
                int gold = sober.Run.Gold, rage = sober.Hero.RagePotions;
                var result = sober.Run.Choose(2);
                if (!result.Won) continue;
                Assert.That(sober.Hero.RagePotions, Is.EqualTo(rage));
                Assert.That(sober.Run.Gold, Is.GreaterThan(gold + DenEventTuning.Gold(30, 1)), "the rage potion became gold");
                return;
            }

            Assert.Fail("the pack never opened");
        }

        [Test]
        public void Event_gold_goes_through_the_heirs_run_gold()
        {
            var lean = At(DenEventId.CarvedHall, Knight(GeneId.Hiccups), 5, 2);
            Assert.That(lean.Run.Profile.RunGoldScale, Is.EqualTo(1.2).Within(1e-9));
            int gold = lean.Run.Gold;
            lean.Run.Choose(1);
            Assert.That(lean.Run.Gold - gold, Is.EqualTo((int)Math.Round(DenEventTuning.Gold(15, 2) * 1.2, MidpointRounding.AwayFromZero)), "15 a floor on floor 2 (on the rooms' gold scale), +20%");
        }

        [Test]
        public void The_Codex_learns_the_event_and_the_choice_taken()
        {
            var den = At(DenEventId.TitheBowl);
            Assert.That(den.Run.Stats.Meetings[DenEventCatalog.Key(DenEventId.TitheBowl)], Is.EqualTo(1));
            Assert.That(den.Run.Stats.Meetings.ContainsKey(DenEventCatalog.Key(DenEventId.TitheBowl, 2)), Is.False);
            den.Run.Choose(2);

            var codex = new Codex();
            codex.Absorb(den.Run.Stats);
            Assert.That(codex.Meetings(DenEventCatalog.Key(DenEventId.TitheBowl)), Is.EqualTo(1));
            Assert.That(codex.Meetings(DenEventCatalog.Key(DenEventId.TitheBowl, 2)), Is.EqualTo(1));
            Assert.That(codex.Meetings(DenEventCatalog.Key(DenEventId.TitheBowl, 0)), Is.EqualTo(0));
            Assert.That(codex.Meetings(DenEventCatalog.Key(DenEventId.ShutGate)), Is.EqualTo(0));
        }

        // ---------- The bots ----------

        [Test]
        public void A_bot_heals_when_hurt_and_takes_the_gold_when_whole()
        {
            var whole = At(DenEventId.TitheBowl);
            Assert.That(DenEventBot.Choose(whole.Run, PilotSkill.Human, BotPolicy.Sensible()), Is.EqualTo(1));

            var hurt = At(DenEventId.TitheBowl, null, 5, 5);
            hurt.Hero.TakeDamage(hurt.Hero.Hp * 6 / 10);
            Assert.That(DenEventBot.Choose(hurt.Run, PilotSkill.Human, BotPolicy.Sensible()), Is.EqualTo(0));

            // Blood is never spent near the line where the bot would drink or leave.
            var low = At(DenEventId.QuenchingTrough);
            low.Hero.TakeDamage(low.Hero.Hp * 55 / 100);
            Assert.That(DenEventBot.Choose(low.Run, PilotSkill.Human, BotPolicy.Sensible()), Is.Not.EqualTo(0));
        }

        [Test]
        public void A_bot_signs_the_line_its_hands_can_keep()
        {
            var den = At(DenEventId.OpenLedger, null, 5, 3);
            Assert.That(DenEventBot.Choose(den.Run, PilotSkill.Perfect, BotPolicy.Sensible()), Is.EqualTo(0));
            Assert.That(DenEventBot.Choose(den.Run, PilotSkill.Novice, BotPolicy.Sensible()), Is.Not.EqualTo(0));
            Assert.That(DenEventBot.Clumsiness(PilotSkill.Perfect), Is.EqualTo(0));
            Assert.That(DenEventBot.Clumsiness(PilotSkill.Novice), Is.EqualTo(1));
        }

        [Test]
        public void A_bot_that_means_to_leave_here_never_lets_the_gate_shut()
        {
            var den = At(DenEventId.ShutGate, null, 5, 2);
            Assert.That(DenEventBot.Choose(den.Run, PilotSkill.Human, BotPolicy.Pushing(2)), Is.EqualTo(1));
            Assert.That(DenEventBot.Choose(den.Run, PilotSkill.Human, BotPolicy.Greedy()), Is.EqualTo(0), "double gold for a gate it would not use");
        }

        [Test]
        public void Bots_never_reach_for_a_choice_they_cannot_take_and_runs_end()
        {
            foreach (var skill in new[] { PilotSkill.Novice, PilotSkill.Human, PilotSkill.Perfect })
            {
                int cards = 0;
                for (ulong seed = 1; seed <= 25; seed++)
                {
                    RunSimulator.Simulate(new RunSetup(Knight(GeneId.Collector), seed), skill, BotPolicy.Sensible(), seed, false, (run, duel) => run.EventOffered += card => cards++);
                }

                Assert.That(cards, Is.GreaterThan(5));
            }
        }
    }
}
