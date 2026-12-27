using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Simulation;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests.Patterns
{
    /// <summary>
    /// DESIGN, "Fair difficulty": no pattern can be scheduled that the Perfect
    /// pilot cannot beat at depth 40. <see cref="PatternContractTests"/> checks
    /// it for a plain hero; here every enemy throws its own moves, at the end of
    /// its own wobble, at heroes with every gene, every curse and the whole pact.
    /// </summary>
    public sealed class PatternExtremesTests
    {
        private const int Depth = 40;

        private static readonly double[] Wobbles = { -1, 0, 1 };

        private static IEnumerable<(string Name, HeroProfile Profile)> Heroes()
        {
            foreach (var info in HeroClassCatalog.All) yield return (info.Name, SimFamilies.Profile(info.Id));
            foreach (var gene in GeneCatalog.All) yield return (gene.Name, SimFamilies.Profile(HeroClassId.Knight, new[] { gene.Id }));
            yield return ("every curse", SimFamilies.Profile(HeroClassId.Knight, curses: CurseCatalog.All.Select(c => c.Id)));
            var pact = new Pact();
            foreach (var condition in PactCatalog.All) pact = pact.With(condition.Id, condition.MaxRank);
            yield return ("the whole pact", SimFamilies.Profile(HeroClassId.Knight, pact: pact));
            yield return ("every curse and the whole pact, a Magpie Brute", SimFamilies.Profile(HeroClassId.Brute, new[] { GeneId.Daydreamer, GeneId.Clumsy, GeneId.ShakyHands }, curses: CurseCatalog.All.Select(c => c.Id), pact: pact));
        }

        private static IEnumerable<(EnemyDefinition Foe, PatternId Move)> Attacks()
        {
            foreach (var biome in BiomeCatalog.All)
            {
                foreach (var set in biome.Residents.Concat(biome.Wanderers))
                {
                    foreach (var move in set.Moves.Where(m => m != PatternId.WeakSpot)) yield return (EnemyCatalog.Find(set.EnemyId), move);
                }
            }

            foreach (var boss in BossCatalog.All)
            {
                foreach (var move in Enum.GetValues(typeof(PatternId)).Cast<PatternId>().Where(m => m != PatternId.WeakSpot)) yield return (EnemyCatalog.BossDefinition(boss.Id), move);
            }
        }

        [Test]
        public void No_enemy_throws_an_attack_that_a_perfect_hand_cannot_answer()
        {
            var problems = new SortedDictionary<string, string>();
            int answered = 0;
            var shortest = new SortedDictionary<PatternId, (double Seconds, string Case)>();
            foreach (var hero in Heroes())
            {
                foreach (var attack in Attacks())
                {
                    foreach (double wobble in Wobbles)
                    {
                        var traits = attack.Foe.Traits;
                        if (wobble != 0 && traits.WindupJitter <= 0) continue;
                        foreach (bool lulled in new[] { false, true })
                        {
                            var context = Duel.AttackContext(hero.Profile, traits, Depth, 1 + wobble * traits.WindupJitter, lulled, hero.Profile.Timing);
                            for (ulong seed = 1; seed <= 3; seed++)
                            {
                                var challenge = PatternFactory.Create(attack.Move, context, new SeededRandom(seed * 31));
                                var verdicts = ChallengeRunner.Play(challenge, PilotSkill.Perfect, seed);
                                answered++;
                                if (!shortest.TryGetValue(attack.Move, out var least) || challenge.Duration < least.Seconds) shortest[attack.Move] = (challenge.Duration, $"{attack.Foe.Name}, {hero.Name}, speed {context.Speed:0.00}, {verdicts[0].Judgement}");
                                if (verdicts.Count > 0 && verdicts.All(v => v.Landed)) continue;
                                string key = $"{attack.Move} of {attack.Foe.Name}, wobble {wobble}";
                                problems[key] = $"{key}: {hero.Name}, speed {context.Speed:0.00}, {challenge.Duration:0.00} s";
                            }
                        }
                    }
                }
            }

            foreach (var pair in shortest) TestContext.WriteLine($"{pair.Key}: {pair.Value.Seconds:0.00} s ({pair.Value.Case})");
            Assert.That(problems.Values, Is.Empty, string.Join("\n", problems.Values));
            Assert.That(answered, Is.GreaterThan(10000));
        }

        [Test]
        public void Every_hero_can_finish_their_own_turn_at_any_speed()
        {
            var problems = new List<string>();
            foreach (var hero in Heroes().Where(h => h.Profile.Timing.SlipChance <= 0))
            {
                var traits = EnemyCatalog.Servant.Traits;
                var context = Duel.AttackContext(hero.Profile, traits, Depth, 1, false, hero.Profile.Timing);
                for (ulong seed = 1; seed <= 5; seed++)
                {
                    var chain = PatternFactory.CreateAttackChain(Duel.ChainStyleFor(hero.Profile), context, new SeededRandom(seed));
                    if (!ChallengeRunner.Play(chain, PilotSkill.Perfect, seed).All(v => v.Landed)) problems.Add($"{hero.Name}: chain, beats {chain.BeatSpacing:0.00} s apart");
                    var stagger = PatternFactory.CreateStagger(true, context, new SeededRandom(seed));
                    ChallengeRunner.Play(stagger, PilotSkill.Perfect, seed);
                    if (!stagger.FinisherLanded) problems.Add($"{hero.Name}: finisher in {stagger.Window:0.00} s");
                    var spot = PatternFactory.Create(PatternId.WeakSpot, context, new SeededRandom(seed));
                    if (!ChallengeRunner.Play(spot, PilotSkill.Perfect, seed).All(v => v.Landed)) problems.Add($"{hero.Name}: weak spot open {spot.Duration:0.00} s");
                }
            }

            Assert.That(problems.Distinct(), Is.Empty, string.Join("\n", problems.Distinct()));
        }
    }
}
