using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Simulation;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>
    /// A den event's card says in numbers what a choice does. Every choice of
    /// every card is taken here by heirs who bend the rules (potions refused,
    /// traded or capped, prices haggled, gold scaled), and what the card
    /// promised is compared with what the run then did.
    /// </summary>
    public sealed class DenEventPromiseTests
    {
        private static readonly (string Name, GeneId[] Genes, bool FullBag)[] Heirs =
        {
            ("a plain Knight", new GeneId[0], false),
            ("a Magpie", new[] { GeneId.Magpie }, false),
            ("a Teetotaler", new[] { GeneId.Teetotaler }, false),
            ("a Glutton with room", new[] { GeneId.Glutton }, false),
            ("a Glutton with a full bag", new[] { GeneId.Glutton }, true),
            ("a Silver Tongue", new[] { GeneId.SilverTongue }, false),
            ("a Hiccups heir", new[] { GeneId.Hiccups }, false),
        };

        private static Run Deal(DenEventId id, GeneId[] genes, bool fullBag, ulong seed)
        {
            var profile = new HeroProfileBuilder().WithGenes(genes).WithParentName("Kaan").Build();
            var run = new Run(new RunSetup(profile, seed) { StartFloor = 4 });
            var duel = new Duel(run);
            var pilot = new ChallengePilot(PilotSkill.Perfect, new SeededRandom(seed + 100));
            run.ForceEvent(id);
            run.Start();
            int guard = 0;
            while (run.Phase == RunPhase.Fighting)
            {
                Assert.That(++guard, Is.LessThan(3000), "the fight never ends");
                pilot.Play(duel.NextChallenge().Challenge);
                duel.Complete();
            }

            run.AddGold(1000);
            if (fullBag)
            {
                while (run.Hero.TryAddHealthPotion()) { }
                while (run.Hero.TryAddRagePotion()) { }
            }

            run.NextEncounter();
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Crossroads));
            return run;
        }

        private static int Sum(string text, string pattern) =>
            Regex.Matches(text, pattern, RegexOptions.IgnoreCase).Cast<Match>().Sum(m => int.Parse(m.Groups[1].Value));

        [Test]
        public void Every_choice_gives_and_takes_what_its_card_says()
        {
            var wrong = new List<string>();
            int taken = 0;
            foreach (var heir in Heirs)
            {
                foreach (var info in DenEventCatalog.All)
                {
                    for (int choice = 0; choice < info.Choices.Count; choice++)
                    {
                        // A vow and a line of the Ledger pay later: they have tests of their own.
                        if (info.Choices[choice].Win.Any(e => e.Kind == DenEffectKind.Vow || e.Kind == DenEffectKind.Trial)) continue;
                        for (ulong seed = 1; seed <= (info.Choices[choice].IsRisky ? 4UL : 1UL); seed++)
                        {
                            var run = Deal(info.Id, heir.Genes, heir.FullBag, seed);
                            var option = run.CurrentEvent.Options[choice];
                            if (!option.Available) continue;
                            string stakes = option.Stakes;
                            int gold = run.Gold, hp = run.Hero.Hp, health = run.Hero.HealthPotions, rage = run.Hero.RagePotions;
                            var result = run.Choose(choice);
                            if (option.Info.IsRisky)
                            {
                                // "60%: ... . 40%: ...": only the half that came up counts, after what was paid up front.
                                int second = stakes.IndexOf(". " + (100 - option.Info.Odds) + "%", StringComparison.Ordinal);
                                int first = stakes.IndexOf(option.Info.Odds + "%", StringComparison.Ordinal);
                                Assert.That(second, Is.GreaterThan(first), stakes);
                                stakes = stakes.Substring(0, first) + (result.Won ? stakes.Substring(first, second - first) : stakes.Substring(second));
                            }

                            taken++;
                            string who = $"{info.Id}, \"{option.Label}\", {heir.Name}, seed {seed}: \"{option.Stakes}\"";
                            int promisedGold = Sum(stakes, @"\+(\d+) gold") - Sum(stakes, @"pay (\d+) gold") - Sum(stakes, @"lose (\d+) gold");
                            if (run.Gold - gold != promisedGold) wrong.Add($"{who} said {promisedGold} gold and gave {run.Gold - gold}");
                            int promisedHealth = Regex.Matches(stakes, "a health potion", RegexOptions.IgnoreCase).Count, promisedRage = Regex.Matches(stakes, "a rage potion", RegexOptions.IgnoreCase).Count;
                            if (run.Hero.HealthPotions - health != promisedHealth) wrong.Add($"{who} gave {run.Hero.HealthPotions - health} health potions");
                            if (run.Hero.RagePotions - rage != promisedRage) wrong.Add($"{who} gave {run.Hero.RagePotions - rage} rage potions");
                            int promisedHp = Math.Min(run.Hero.MaxHp - hp, Sum(stakes, @"heal (\d+) HP")) - Sum(stakes, @"lose (\d+) HP");
                            if (run.Hero.Hp - hp != promisedHp) wrong.Add($"{who} said {promisedHp} HP and gave {run.Hero.Hp - hp}");
                        }
                    }
                }
            }

            Assert.That(taken, Is.GreaterThan(150));
            Assert.That(wrong, Is.Empty, string.Join("\n", wrong));
        }

        [Test]
        public void The_Ledgers_hard_line_offers_a_Teetotaler_the_gold_it_will_pay()
        {
            for (ulong seed = 1; seed <= 5; seed++)
            {
                var run = Deal(DenEventId.OpenLedger, new[] { GeneId.Teetotaler }, false, seed);
                string stakes = run.CurrentEvent.Options[0].Stakes;
                Assert.That(stakes, Does.Not.Contain("rage potion"));
                int promised = Sum(stakes, @"\+(\d+) gold");
                var paid = new List<RunNote>();
                run.Noted += n => paid.Add(n);
                var duel = new Duel(run);
                var pilot = new ChallengePilot(PilotSkill.Perfect, new SeededRandom(seed + 200));
                run.Choose(0);
                run.NextEncounter();
                int guard = 0;
                while (run.Phase == RunPhase.Fighting && ++guard < 3000)
                {
                    pilot.Play(duel.NextChallenge().Challenge);
                    duel.Complete();
                }

                var won = paid.Where(n => n.Kind == RunNoteKind.TrialWon).ToList();
                if (won.Count == 0) continue;
                Assert.That(won[0].Amount, Is.EqualTo(promised));
                return;
            }

            Assert.Fail("no hard line was ever kept");
        }
    }
}
