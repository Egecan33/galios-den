using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Model;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Rules;
using GaliosDen.Core.Runs;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests.Runs
{
    /// <summary>
    /// Every way out of a fight or a run keeps the same books: a kill, a
    /// Bargain, the Gatekey, a room, a gift of potions with a full bag, a
    /// killing blow the Second Wind turns aside.
    /// </summary>
    public sealed class RunEndingsTests
    {
        private static HeroProfile Heir(GeneId gene, params HeirloomId[] heirlooms) =>
            new HeroProfileBuilder().WithGenes(gene).WithHeirlooms(heirlooms).Build();

        /// <summary>The enemy up falls as it does when the duel ends the fight.</summary>
        private static void Kill(Run run)
        {
            run.Current.Enemy.TakeDamage(run.Current.Enemy.Hp);
            run.OnEnemyDefeated();
        }

        /// <summary>Stands at the last boss of the Boss Rush, wounded enough to bargain.</summary>
        private static Run LastRushBoss()
        {
            var run = new Run(new RunSetup(Heir(GeneId.SilverTongue), 5, GameModeId.BossRush));
            run.Start();
            for (int i = 0; i < run.Rules.BossRushSequence.Count - 1; i++)
            {
                Kill(run);
                run.Descend();
            }

            run.Current.Enemy.TakeDamage(run.Current.Enemy.MaxHp * 6 / 10);
            return run;
        }

        [TestCase(false)]
        [TestCase(true)]
        public void The_last_rush_floor_is_cleared_by_a_kill_and_by_a_bargain_alike(bool bargain)
        {
            var run = LastRushBoss();
            int bosses = run.Rules.BossRushSequence.Count;
            Assert.That(run.CanBargain, Is.True);
            var order = new List<string>();
            run.FloorCleared += floor => order.Add("floor " + floor);
            run.Ended += result => order.Add(result.Outcome.ToString());

            if (bargain) run.Bargain();
            else Kill(run);

            Assert.That(run.Phase, Is.EqualTo(RunPhase.Escaped));
            Assert.That(run.Stats.FloorsCleared, Is.EqualTo(bosses), "every boss floor was cleared");
            Assert.That(order, Is.EqualTo(new[] { "floor " + run.Floor, "Escaped" }));
            Assert.That(run.Stats.BossesDefeated.Count, Is.EqualTo(bargain ? bosses - 1 : bosses), "a bargain is not a kill");
            Assert.That(run.Gold, Is.GreaterThanOrEqualTo(0));
        }

        [Test]
        public void A_Gluttons_full_belt_turns_the_rush_potion_into_gold()
        {
            var run = new Run(new RunSetup(Heir(GeneId.Glutton), 6, GameModeId.BossRush));
            run.Start();
            run.GivePotions(9, 0);
            int belt = run.Hero.HealthPotions;
            Assert.That(belt, Is.EqualTo(run.Profile.PotionCap));
            Kill(run);
            int gold = run.Gold;
            run.Descend();
            Assert.That(run.Hero.HealthPotions, Is.EqualTo(belt));
            Assert.That(run.Gold - gold, Is.EqualTo(run.Profile.CappedPotionGoldPerFloor * run.Floor), "the potion between bosses is not lost");
        }

        [Test]
        public void A_Gluttons_full_belt_turns_the_gauntlet_potion_into_gold()
        {
            var run = new Run(new RunSetup(Heir(GeneId.Glutton), 7, GameModeId.Gauntlet));
            int looted = 0;
            run.LootDropped += loot => looted += loot.Gold;
            run.Start();
            run.GivePotions(9, 0);
            for (int i = 0; i < run.Rules.GauntletPotionKills; i++)
            {
                if (i > 0) run.NextEncounter();
                Kill(run);
            }

            Assert.That(run.Gold - looted, Is.EqualTo(run.Profile.CappedPotionGoldPerFloor * run.Floor), "the tenth kill's potion is not lost");
        }

        /// <summary>A den whose Ledger was signed after the first fight, standing in the second.</summary>
        private static Run Signed(int line, List<RunNote> notes, HeroProfile heir = null)
        {
            var run = new Run(new RunSetup(heir ?? Heir(GeneId.IronGut, HeirloomId.Gatekey), 5) { StartFloor = 2 });
            run.Noted += notes.Add;
            run.ForceEvent(DenEventId.OpenLedger);
            run.Start();
            Kill(run);
            run.NextEncounter();
            run.Choose(line);
            run.NextEncounter();
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Fighting));
            return run;
        }

        [Test]
        public void Walking_past_the_signed_fight_loses_the_Ledgers_line()
        {
            var notes = new List<RunNote>();
            var run = Signed(1, notes);
            for (int i = 0; i < DenEventTuning.TrialPerfects; i++) run.CountJudgement(StrikeJudgement.Perfect);
            int gold = run.Gold;
            run.UseGatekey();
            Assert.That(run.Trial, Is.Null, "the line is for the next fight only");
            Assert.That(notes.Count(n => n.Kind == RunNoteKind.TrialLost), Is.EqualTo(1));
            Assert.That(run.Gold, Is.EqualTo(gold));

            // Perfects from the fight that was walked past never pay out in a later one.
            while (run.Phase != RunPhase.Fighting)
            {
                if (run.Phase == RunPhase.EventRoom) run.ResolveRoom(ChallengeVerdict.Failed(StrikeJudgement.Late));
                else run.NextEncounter();
            }

            Kill(run);
            Assert.That(notes.Any(n => n.Kind == RunNoteKind.TrialWon), Is.False);
        }

        [Test]
        public void A_blow_the_Second_Wind_answered_still_breaks_the_untouched_line()
        {
            var heir = Heir(GeneId.IronGut);
            heir.SecondWindShare = LegacyCatalog.SecondWindHpShare;
            var notes = new List<RunNote>();
            var run = Signed(0, notes, heir);
            var duel = new Duel(run);
            run.Hero.TakeDamage(run.Hero.Hp - 1);
            int guard = 0;
            while (!run.Hero.SecondWindUsed)
            {
                Assert.That(++guard, Is.LessThan(50), "nothing ever landed");
                duel.NextChallenge();
                duel.Resolve(ChallengeVerdict.Failed(StrikeJudgement.Late));
            }

            Kill(run);
            Assert.That(notes.Single(n => n.Kind == RunNoteKind.TrialWon || n.Kind == RunNoteKind.TrialLost).Kind, Is.EqualTo(RunNoteKind.TrialLost));
        }

        [Test]
        public void Second_Wind_never_reports_health_it_did_not_take()
        {
            var profile = HeroProfile.Basic(100, 0, 0);
            profile.SecondWindShare = 0.5;
            var whole = new Hero(profile);
            whole.TakeDamage(20);
            int before = whole.Hp;
            int lost = whole.TakeDamage(500);
            Assert.That(whole.SecondWindUsed, Is.True);
            Assert.That(whole.Hp, Is.EqualTo(before - lost), "what the blow says it took is what the bar shows");
            Assert.That(whole.Hp, Is.GreaterThanOrEqualTo(50), "a killing blow leaves at least half");

            var hurt = new Hero(profile);
            hurt.TakeDamage(80);
            Assert.That(hurt.TakeDamage(500), Is.Zero);
            Assert.That(hurt.Hp, Is.EqualTo(50));
        }
    }
}
