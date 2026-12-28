using System;
using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Model;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Rules;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Simulation;
using NUnit.Framework;

namespace GaliosDen.Core.Tests.Patterns
{
    /// <summary>A gene that changes how attacks are answered changes it for every attack it speaks of.</summary>
    public sealed class GeneReachTests
    {
        [TestCase(GeneId.Lightfoot, 1.4)]
        [TestCase(GeneId.HeavyStep, 0.75)]
        public void The_dodge_window_genes_reach_the_sweep_which_can_only_be_dodged(GeneId gene, double scale)
        {
            TimingWindows Sweep(params GeneId[] genes) =>
                ((SweepAttack)PatternFactory.Create(PatternId.Sweep, Contexts.Basic(SimFamilies.Profile(HeroClassId.Knight, genes).Timing), new SeededRandom(1))).Windows;

            var plain = Sweep();
            var changed = Sweep(gene);
            Assert.That(changed.GoodEarly, Is.EqualTo(plain.GoodEarly * scale).Within(1e-9));
            Assert.That(changed.GoodLate, Is.EqualTo(plain.GoodLate * scale).Within(1e-9));
        }

        /// <summary>The first attacks of many fights, never answered: their pattern, their verdict events and the damage they gave back.</summary>
        private static List<(PatternId Pattern, List<DuelEvent> Events, int Depth)> SleptThrough(int startFloor, int seeds)
        {
            var firsts = new List<(PatternId, List<DuelEvent>, int)>();
            var profile = SimFamilies.Profile(HeroClassId.Knight, new[] { GeneId.Sleepwalker });
            for (ulong seed = 1; seed <= (ulong)seeds; seed++)
            {
                var run = new Run(new RunSetup(profile, seed) { StartFloor = startFloor });
                var duel = new Duel(run);
                run.Start();
                if (run.Phase != RunPhase.Fighting || run.Current.Enemy.Kind == EnemyKind.Monk) continue;
                var step = duel.NextChallenge();
                var events = new List<DuelEvent>();
                duel.EventRaised += events.Add;
                ChallengeRunner.Idle(step.Challenge);
                duel.Complete();
                firsts.Add((step.Pattern.Value, events, run.Current.Depth));
            }

            return firsts;
        }

        [Test]
        public void A_Sleepwalker_sleeps_through_the_whole_first_attack_both_rings_of_a_Twin_Strike()
        {
            var twins = SleptThrough(1, 120).Concat(SleptThrough(10, 120)).Where(f => f.Pattern == PatternId.Twin).ToList();
            Assert.That(twins, Is.Not.Empty);
            foreach (var twin in twins)
            {
                Assert.That(twin.Events.Count(e => e.Kind == DuelEventKind.HeroHit && e.Source == BlowSource.Attack), Is.Zero, "the second ring landed");
                Assert.That(twin.Events.Count(e => e.Kind == DuelEventKind.Parried), Is.EqualTo(2));
                Assert.That(twin.Events.Count(e => e.Kind == DuelEventKind.Noted && e.Note == DuelNote.Sleepwalk), Is.EqualTo(1), "one attack, one line");
            }
        }

        [Test]
        public void A_bomb_sent_back_asleep_hits_no_harder_than_one_sent_back_awake()
        {
            var bombs = SleptThrough(4, 250).Concat(SleptThrough(7, 250)).Where(f => f.Pattern == PatternId.Bomb).ToList();
            Assert.That(bombs.Count, Is.GreaterThan(5));
            var profile = SimFamilies.Profile(HeroClassId.Knight, new[] { GeneId.Sleepwalker });
            foreach (var bomb in bombs)
            {
                var back = bomb.Events.Single(e => e.Kind == DuelEventKind.EnemyHit && e.Source == BlowSource.Return);
                double strongest = (Balance.HeroAttackMax(bomb.Depth, 0) + profile.AttackBonus) * BombAttack.ReturnDamageScale * profile.OutgoingScale;
                Assert.That(back.Amount, Is.LessThanOrEqualTo(Math.Ceiling(strongest)));
            }
        }
    }
}
