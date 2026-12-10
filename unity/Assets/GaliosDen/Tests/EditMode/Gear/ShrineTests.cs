using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Core.Simulation;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    public sealed class ShrineTests
    {
        /// <summary>A family with a fortune in the wallet.</summary>
        internal static Progression Rich(ulong seed = 1, int gold = 5_000_000)
        {
            var family = Progression.NewGame(new SeededRandom(seed));
            family.Record(new RunReport { Outcome = RunOutcome.Escaped, Floor = 3, GoldCarried = gold });
            return family;
        }

        private static List<GearRarity> Pulls(Progression family, int batches, int size, IRandom random)
        {
            var list = new List<GearRarity>();
            for (int i = 0; i < batches; i++)
            {
                var result = family.PullShrine(size, random);
                Assert.That(result, Is.Not.Null);
                list.AddRange(result.Pulls.Select(p => p.Rarity));
            }

            return list;
        }

        [Test]
        public void The_rolled_rarities_follow_the_shrine_rates_over_a_large_sample()
        {
            var random = new SeededRandom(2024);
            var counts = new int[GearRarities.Count];
            const int samples = 200000;
            for (int i = 0; i < samples; i++) counts[(int)GearRoller.RollRarity(ShrineTuning.RatePercent, GearRarity.Common, random)]++;
            var rates = new[] { 50, 30, 14, 5, 1 };
            for (int r = 0; r < counts.Length; r++)
            {
                Assert.That(counts[r] * 100.0 / samples, Is.EqualTo(rates[r]).Within(0.4), ((GearRarity)r).ToString());
            }
        }

        [Test]
        public void With_pity_the_pulls_land_a_little_above_the_plain_rates_and_never_below()
        {
            var family = Rich(3);
            var rarities = Pulls(family, 3000, 10, new SeededRandom(11));
            double Share(GearRarity r) => rarities.Count(x => x == r) * 100.0 / rarities.Count;
            TestContext.WriteLine($"common {Share(GearRarity.Common):F1} uncommon {Share(GearRarity.Uncommon):F1} rare {Share(GearRarity.Rare):F1} epic {Share(GearRarity.Epic):F1} legendary {Share(GearRarity.Legendary):F1}");
            Assert.That(Share(GearRarity.Common), Is.InRange(44.0, 50.5));
            Assert.That(Share(GearRarity.Uncommon), Is.InRange(26.0, 30.5));
            // Pity lifts only Epic and Legendary, so the Rare share sits on its plain 14%: the floor allows three
            // standard errors (0.2 points at 30,000 pulls). It was 14.0 exactly until the shiny draw moved the stream (13.9).
            Assert.That(Share(GearRarity.Rare), Is.InRange(13.4, 17.5));
            Assert.That(Share(GearRarity.Epic), Is.InRange(5.0, 8.0));
            Assert.That(Share(GearRarity.Legendary), Is.InRange(1.0, 3.5));
        }

        [Test]
        public void An_epic_comes_within_twenty_pulls_and_a_legendary_within_sixty_whatever_the_dice_say()
        {
            for (ulong seed = 1; seed <= 60; seed++)
            {
                var family = Rich(seed);
                var random = new SeededRandom(seed * 13);
                int sinceEpic = 0;
                int sinceLegendary = 0;
                for (int i = 0; i < 400; i++)
                {
                    var rarity = Pulls(family, 1, 1, random)[0];
                    sinceEpic++;
                    sinceLegendary++;
                    if (rarity >= GearRarity.Epic) sinceEpic = 0;
                    if (rarity == GearRarity.Legendary) sinceLegendary = 0;
                    Assert.That(sinceEpic, Is.LessThan(ShrineTuning.EpicPity), $"seed {seed}, pull {i + 1}");
                    Assert.That(sinceLegendary, Is.LessThan(ShrineTuning.LegendaryPity + 0), $"seed {seed}, pull {i + 1}");
                }
            }
        }

        [Test]
        public void Pity_is_exact_when_every_roll_is_as_bad_as_it_can_be()
        {
            var family = Rich();
            var random = TestRandom.AlwaysLow();
            var rarities = Pulls(family, 60, 1, random);
            for (int i = 0; i < rarities.Count; i++)
            {
                GearRarity expected = i == 59 ? GearRarity.Legendary : (i + 1) % 20 == 0 ? GearRarity.Epic : GearRarity.Common;
                Assert.That(rarities[i], Is.EqualTo(expected), "pull " + (i + 1));
            }
        }

        [Test]
        public void The_pity_counters_and_the_guarantee_flag_are_reported()
        {
            var family = Rich();
            var random = TestRandom.AlwaysLow();
            Assert.That(family.Gear.Pity.PullsToEpic, Is.EqualTo(20));
            Assert.That(family.Gear.Pity.PullsToLegendary, Is.EqualTo(60));
            for (int i = 0; i < 19; i++) family.PullShrine(1, random);
            Assert.That(family.Gear.Pity.SinceEpic, Is.EqualTo(19));
            Assert.That(family.Gear.Pity.PullsToEpic, Is.EqualTo(1));
            var pull = family.PullShrine(1, random).Pulls[0];
            Assert.That(pull.Guarantee, Is.EqualTo(PullGuarantee.EpicPity));
            Assert.That(pull.Rarity, Is.EqualTo(GearRarity.Epic));
            Assert.That(family.Gear.Pity.SinceEpic, Is.EqualTo(0));
            Assert.That(family.Gear.Pity.SinceLegendary, Is.EqualTo(20));
            Assert.That(family.Gear.Pity.TotalPulls, Is.EqualTo(20));
        }

        [Test]
        public void A_ten_pull_always_holds_a_rare_or_better_and_costs_less_than_ten_singles()
        {
            Assert.That(ShrineTuning.TenPullCost, Is.LessThan(10 * ShrineTuning.SinglePullCost));
            Assert.That(ShrineTuning.TenPullCost, Is.GreaterThanOrEqualTo(7 * ShrineTuning.SinglePullCost));
            for (ulong seed = 1; seed <= 300; seed++)
            {
                var family = Rich(seed);
                var result = family.PullShrine(10, new SeededRandom(seed * 7));
                Assert.That(result.Pulls.Count, Is.EqualTo(10));
                Assert.That(result.Pulls.Any(p => p.Rarity >= GearRarity.Rare), Is.True, "seed " + seed);
                Assert.That(result.GoldSpent, Is.EqualTo(ShrineTuning.TenPullCost));
            }

            var worst = Rich().PullShrine(10, TestRandom.AlwaysLow());
            Assert.That(worst.Pulls.Take(9).All(p => p.Rarity == GearRarity.Common), Is.True);
            Assert.That(worst.Pulls[9].Rarity, Is.EqualTo(GearRarity.Rare));
            Assert.That(worst.Pulls[9].Guarantee, Is.EqualTo(PullGuarantee.TenPull));
        }

        [Test]
        public void Pulls_cost_gold_and_a_poor_family_gets_nothing_and_loses_nothing()
        {
            var family = Rich(1, 0);
            while (family.PullShrine(1, new SeededRandom(1)) != null) { }
            int owned = family.Gear.Stash.Count;
            int pulls = family.Gear.Pity.TotalPulls;
            int wallet = family.Wallet;
            Assert.That(wallet, Is.LessThan(ShrineTuning.SinglePullCost));
            Assert.That(family.CheckShrine(1), Is.EqualTo(ShrineCheck.NeedsGold));
            Assert.That(family.PullShrine(1, new SeededRandom(1)), Is.Null);
            Assert.That(family.Wallet, Is.EqualTo(wallet));
            Assert.That(family.Gear.Stash.Count, Is.EqualTo(owned));
            Assert.That(family.Gear.Pity.TotalPulls, Is.EqualTo(pulls));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => family.ShrineCost(5));

            var rich = Rich();
            int before = rich.Wallet;
            rich.PullShrine(1, new SeededRandom(1));
            Assert.That(before - rich.Wallet, Is.EqualTo(ShrineTuning.SinglePullCost));
            before = rich.Wallet;
            rich.PullShrine(10, new SeededRandom(1));
            Assert.That(before - rich.Wallet, Is.EqualTo(ShrineTuning.TenPullCost));
        }

        [Test]
        public void A_duplicate_becomes_shards_and_a_new_item_goes_to_the_stash()
        {
            var family = Rich();
            var random = TestRandom.AlwaysLow();
            var first = family.PullShrine(1, random).Pulls[0];
            Assert.That(first.IsDuplicate, Is.False);
            Assert.That(first.ShardsGained, Is.EqualTo(0));
            Assert.That(family.Gear.Stash.Count, Is.EqualTo(1));
            Assert.That(family.Gear.Shards, Is.EqualTo(0));

            var second = family.PullShrine(1, random).Pulls[0];
            Assert.That(second.IsDuplicate, Is.True);
            Assert.That(second.ShardsGained, Is.EqualTo(GearTuning.DuplicateShards(GearRarity.Common)));
            Assert.That(second.Item, Is.SameAs(first.Item), "the owned copy");
            Assert.That(family.Gear.Stash.Count, Is.EqualTo(1));
            Assert.That(family.Gear.Shards, Is.EqualTo(GearTuning.DuplicateShards(GearRarity.Common)));

            var batch = family.PullShrine(10, random);
            Assert.That(batch.ShardsGained, Is.EqualTo(batch.Pulls.Sum(p => p.ShardsGained)));
            Assert.That(family.Gear.Shards, Is.EqualTo(GearTuning.DuplicateShards(GearRarity.Common) + batch.ShardsGained));
        }

        [Test]
        public void The_same_base_in_another_rarity_is_not_a_duplicate()
        {
            var family = Rich();
            Assert.That(family.Receive(GearItem.Create("tallow-dagger", GearRarity.Common)).IsDuplicate, Is.False);
            Assert.That(family.Receive(GearItem.Create("tallow-dagger", GearRarity.Rare)).IsDuplicate, Is.False);
            var again = family.Receive(GearItem.Create("tallow-dagger", GearRarity.Rare, 3));
            Assert.That(again.IsDuplicate, Is.True);
            Assert.That(again.ShardsGained, Is.EqualTo(GearTuning.DuplicateShards(GearRarity.Rare)));
            Assert.That(again.Item.Level, Is.EqualTo(0), "the owned copy keeps its own level");
            Assert.That(family.Gear.Stash.Count, Is.EqualTo(2));
        }

        // ---------- Shards ----------

        /// <summary>Duplicates of a Legendary pay 150 shards each: enough shards for any level.</summary>
        private static void FillShards(Progression family, int atLeast)
        {
            while (family.Gear.Shards < atLeast) family.Receive(GearItem.Create("tallow-dagger", GearRarity.Legendary));
        }

        [Test]
        public void Shards_level_an_owned_item_one_step_at_a_time_up_to_plus_eight_at_a_growing_cost()
        {
            foreach (GearRarity rarity in new[] { GearRarity.Common, GearRarity.Rare, GearRarity.Legendary })
            {
                int last = 0;
                for (int level = 0; level < GearTuning.MaxLevel; level++)
                {
                    int cost = GearTuning.LevelCost(rarity, level).Value;
                    Assert.That(cost, Is.GreaterThan(last), $"{rarity} +{level}");
                    last = cost;
                }

                Assert.That(GearTuning.LevelCost(rarity, GearTuning.MaxLevel), Is.Null);
            }

            Assert.That(GearTuning.LevelCost(GearRarity.Legendary, 0), Is.GreaterThan(GearTuning.LevelCost(GearRarity.Common, 0)));

            var family = Rich();
            var item = GearItem.Create("bone-handled-axe", GearRarity.Common);
            family.Receive(item);
            Assert.That(family.CheckLevelUp(item), Is.EqualTo(GearCheck.NeedsShards));
            Assert.That(family.TryLevelUp(item), Is.False);

            var owned = family.Gear.Find(item.Key);
            for (int level = 0; level < GearTuning.MaxLevel; level++)
            {
                int cost = owned.NextLevelCost.Value;
                FillShards(family, cost);
                int shards = family.Gear.Shards;
                Assert.That(family.CheckLevelUp(item), Is.EqualTo(GearCheck.Ok));
                Assert.That(family.TryLevelUp(item), Is.True);
                Assert.That(owned.Level, Is.EqualTo(level + 1));
                Assert.That(family.Gear.Shards, Is.EqualTo(shards - cost), "exactly the cost was taken");
            }

            FillShards(family, 10000);
            Assert.That(family.CheckLevelUp(item), Is.EqualTo(GearCheck.Maxed));
            Assert.That(family.TryLevelUp(item), Is.False);
            Assert.That(owned.Level, Is.EqualTo(8));
            Assert.That(family.CheckLevelUp(GearItem.Create("tallow-dagger", GearRarity.Epic)), Is.EqualTo(GearCheck.NotOwned));
        }

        [Test]
        public void Salvaging_gives_shards_back_with_a_share_of_the_levels_and_frees_the_slot()
        {
            var family = Rich();
            var rare = GearItem.Create("gravemoss-mail", GearRarity.Rare, 0);
            family.Receive(rare);
            family.Equip(rare);
            int shards = family.Salvage(rare);
            Assert.That(shards, Is.EqualTo(GearTuning.SalvageShards(GearRarity.Rare)));
            Assert.That(family.Gear.Shards, Is.EqualTo(shards));
            Assert.That(family.Gear.Stash, Is.Empty);
            Assert.That(family.Gear.Armor, Is.Null, "salvaged gear is taken off");
            Assert.That(family.Salvage(rare), Is.EqualTo(-1));

            var leveled = GearItem.Create("gravemoss-mail", GearRarity.Epic, 3);
            family.Receive(leveled);
            int refund = family.Salvage(leveled);
            int spent = GearTuning.ShardsSpent(GearRarity.Epic, 3);
            Assert.That(refund, Is.EqualTo(GearTuning.SalvageShards(GearRarity.Epic) + (int)(spent * GearTuning.SalvageRefund)));
            Assert.That(GearTuning.SalvageShards(GearRarity.Epic), Is.LessThan(GearTuning.DuplicateShards(GearRarity.Epic)));
        }

        // ---------- Expected pulls ----------

        [Test]
        public void The_first_legendary_takes_about_forty_pulls_and_never_more_than_sixty()
        {
            var stats = GearReport.PullsToFirstLegendary(1500);
            TestContext.WriteLine($"first Legendary: mean {stats.Mean:F1}, median {stats.Median}, p90 {stats.P90}, max {stats.Max}");
            Assert.That(stats.Max, Is.LessThanOrEqualTo(ShrineTuning.LegendaryPity));
            Assert.That(stats.Mean, Is.InRange(34, 48));
            var epic = GearReport.PullsToFirstEpic(1500);
            Assert.That(epic.Max, Is.LessThanOrEqualTo(ShrineTuning.EpicPity));
            Assert.That(epic.Mean, Is.InRange(9, 14));
        }
    }
}
