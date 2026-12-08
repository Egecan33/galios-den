using System.Linq;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using GaliosDen.Core.World;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    public sealed class PackTests
    {
        private static Progression RichAndBeaten(params BossId[] bosses)
        {
            var family = Progression.NewGame(new SeededRandom(5));
            var report = new RunReport { Outcome = RunOutcome.Escaped, Floor = 13, GoldCarried = 5_000_000 };
            report.Stats.BossesDefeated.AddRange(bosses);
            family.Record(report);
            return family;
        }

        [Test]
        public void The_pack_list_has_the_three_named_packs_with_prices_guarantees_and_bosses()
        {
            var crypt = PackCatalog.Get(PackId.CryptCache);
            Assert.That(crypt.Name, Is.EqualTo("Crypt Cache"));
            Assert.That(crypt.ItemCount, Is.EqualTo(3));
            Assert.That(crypt.GuaranteeFloor, Is.EqualTo(GearRarity.Uncommon));
            Assert.That(crypt.RequiredBoss, Is.EqualTo(BossId.Galio));

            var forge = PackCatalog.Get(PackId.ForgeCrate);
            Assert.That(forge.Name, Is.EqualTo("Forge Crate"));
            Assert.That(forge.ItemCount, Is.EqualTo(2));
            Assert.That(forge.Slots.All(s => s == GearSlot.Weapon), Is.True);
            Assert.That(forge.GuaranteeFloor, Is.EqualTo(GearRarity.Rare));
            Assert.That(forge.RequiredBoss, Is.EqualTo(BossId.Hexmother));

            var royal = PackCatalog.Get(PackId.RoyalCoffer);
            Assert.That(royal.Name, Is.EqualTo("Royal Coffer"));
            Assert.That(royal.ItemCount, Is.EqualTo(5));
            Assert.That(royal.GuaranteeFloor, Is.EqualTo(GearRarity.Epic));
            Assert.That(royal.RequiredBoss, Is.EqualTo(BossId.ShadeKnight));

            foreach (var pack in PackCatalog.All)
            {
                Assert.That(pack.Price, Is.GreaterThan(0));
                Assert.That(pack.Summary, Is.Not.Empty);
                Assert.That(PackCatalog.Get(pack.Id), Is.SameAs(pack));
            }

            Assert.That(PackCatalog.All.Select(p => p.Id).Distinct().Count(), Is.EqualTo(PackCatalog.All.Count));
        }

        [Test]
        public void A_pack_is_a_better_deal_per_gold_than_single_pulls_for_what_it_guarantees()
        {
            foreach (var pack in PackCatalog.All)
            {
                Assert.That(pack.Price, Is.LessThanOrEqualTo(pack.ItemCount * ShrineTuning.SinglePullCost * 3), pack.Name);
                Assert.That(pack.Price, Is.GreaterThanOrEqualTo(pack.ItemCount * ShrineTuning.SinglePullCost * 0.6), pack.Name);
            }

            // Later packs hold better things and cost more.
            Assert.That(PackCatalog.Get(PackId.RoyalCoffer).Price, Is.GreaterThan(PackCatalog.Get(PackId.CryptCache).Price));
        }

        [Test]
        public void A_pack_opens_only_after_its_boss_has_fallen_and_with_the_gold()
        {
            var poor = Progression.NewGame(new SeededRandom(1));
            Assert.That(poor.CheckPack(PackId.CryptCache), Is.EqualTo(PackCheck.Locked));
            Assert.That(poor.BuyPack(PackId.CryptCache, new SeededRandom(1)), Is.Null);
            Assert.That(poor.UnlockedPacks, Is.Empty);

            var family = RichAndBeaten(BossId.Galio);
            Assert.That(family.UnlockedPacks.Select(p => p.Id), Is.EqualTo(new[] { PackId.CryptCache }));
            Assert.That(family.CheckPack(PackId.CryptCache), Is.EqualTo(PackCheck.Ok));
            Assert.That(family.CheckPack(PackId.ForgeCrate), Is.EqualTo(PackCheck.Locked));
            Assert.That(family.CheckPack(PackId.RoyalCoffer), Is.EqualTo(PackCheck.Locked));

            var all = RichAndBeaten(BossId.Galio, BossId.Hexmother, BossId.Colossus, BossId.ShadeKnight);
            Assert.That(all.UnlockedPacks.Count, Is.EqualTo(PackCatalog.All.Count));

            // Beaten but broke.
            var broke = Progression.NewGame(new SeededRandom(2));
            var report = new RunReport { Outcome = RunOutcome.Escaped, Floor = 4, GoldCarried = 1 };
            report.Stats.BossesDefeated.Add(BossId.Galio);
            broke.Record(report);
            while (broke.PullShrine(1, new SeededRandom(1)) != null) { }
            Assert.That(broke.Wallet, Is.LessThan(PackCatalog.Get(PackId.CryptCache).Price));
            Assert.That(broke.CheckPack(PackId.CryptCache), Is.EqualTo(PackCheck.NeedsGold));
        }

        [Test]
        public void Buying_a_pack_takes_its_price_and_fills_the_stash()
        {
            var family = RichAndBeaten(BossId.Galio);
            int wallet = family.Wallet;
            var result = family.BuyPack(PackId.CryptCache, new SeededRandom(9));
            Assert.That(result, Is.Not.Null);
            Assert.That(wallet - family.Wallet, Is.EqualTo(result.Pack.Price));
            Assert.That(result.GoldSpent, Is.EqualTo(result.Pack.Price));
            Assert.That(result.Grants.Count, Is.EqualTo(3));
            foreach (var grant in result.Grants) Assert.That(family.Gear.Owns(grant.Item), Is.True);
            Assert.That(family.Gear.Stash.Count, Is.EqualTo(result.Grants.Count(g => g.IsNew)));
            Assert.That(family.Gear.Pity.TotalPulls, Is.EqualTo(0), "packs leave the shrine's pity alone");
        }

        [Test]
        public void Every_pack_holds_what_it_guarantees_whatever_the_dice_say()
        {
            foreach (var pack in PackCatalog.All)
            {
                for (ulong seed = 1; seed <= 400; seed++)
                {
                    var family = RichAndBeaten(BossId.Galio, BossId.Hexmother, BossId.Colossus, BossId.ShadeKnight);
                    var result = family.BuyPack(pack.Id, new SeededRandom(seed * 31));
                    Assert.That(result.Grants.Count, Is.EqualTo(pack.ItemCount));
                    Assert.That(result.Grants.Any(g => g.Item.Rarity >= pack.GuaranteeFloor), Is.True, $"{pack.Name}, seed {seed}");
                    for (int i = 0; i < pack.ItemCount; i++)
                    {
                        if (pack.Slots[i].HasValue) Assert.That(result.Grants[i].Item.Slot, Is.EqualTo(pack.Slots[i].Value), pack.Name);
                    }
                }
            }
        }

        [Test]
        public void With_the_worst_dice_a_pack_still_holds_its_guarantee_and_nothing_better()
        {
            var family = RichAndBeaten(BossId.Galio, BossId.Hexmother, BossId.Colossus, BossId.ShadeKnight);
            foreach (var pack in PackCatalog.All)
            {
                var result = family.BuyPack(pack.Id, TestRandom.AlwaysLow());
                Assert.That(result.Grants.Count(g => g.Item.Rarity >= pack.GuaranteeFloor), Is.EqualTo(1), pack.Name);
                Assert.That(result.Grants.Max(g => (int)g.Item.Rarity), Is.EqualTo((int)pack.GuaranteeFloor), pack.Name);
            }
        }

        [Test]
        public void The_odds_on_the_card_match_what_the_packs_deal()
        {
            foreach (var pack in PackCatalog.All)
            {
                var odds = pack.BestOdds;
                Assert.That(odds.Sum(), Is.EqualTo(100).Within(0.001), pack.Name);
                for (int r = 0; r < (int)pack.GuaranteeFloor; r++) Assert.That(odds[r], Is.EqualTo(0), pack.Name);
                Assert.That(pack.ChanceOfAtLeast(pack.GuaranteeFloor), Is.EqualTo(100).Within(0.001));
                Assert.That(pack.SlotOdds.Sum(), Is.EqualTo(100).Within(0.001));

                var counts = new int[GearRarities.Count];
                const int trials = 20000;
                var random = new SeededRandom(77);
                for (int i = 0; i < trials; i++)
                {
                    var items = PackCatalog.Roll(pack, random);
                    counts[(int)items.Max(item => item.Rarity)]++;
                }

                for (int r = 0; r < counts.Length; r++)
                {
                    Assert.That(counts[r] * 100.0 / trials, Is.EqualTo(odds[r]).Within(1.2), $"{pack.Name} best {(GearRarity)r}");
                }
            }
        }
    }
}
