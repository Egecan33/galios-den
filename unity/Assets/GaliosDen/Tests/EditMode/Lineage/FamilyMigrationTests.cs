using System.Collections.Generic;
using System.Linq;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Randomness;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>Saves written before the living family load into one.</summary>
    public sealed class FamilyMigrationTests
    {
        private static HeirRecord Old(int id, int parent, int generation, string name, string fate, int floor = 0, params string[] bosses) =>
            new HeirRecord
            {
                id = id,
                parentId = parent,
                generation = generation,
                name = name,
                heroClass = "Knight",
                look = LineageTestKit.ParentLook,
                fate = fate,
                fateFloor = floor,
                killer = fate == "Fell" ? "The Hexmother" : string.Empty,
                goldCarried = 300,
                goldBanked = fate == "Escaped" ? 300 : 0,
                bossesDefeated = new List<string>(bosses),
            };

        /// <summary>
        /// A save as the game wrote it before this update: four generations of
        /// chosen heirs and their siblings who stayed home, the current heir
        /// alive, and none of the living family's fields.
        /// </summary>
        private static SaveData OldSave(bool pendingOffer = false)
        {
            var save = Progression.NewGame(new SeededRandom(2)).ToSaveData();
            // The live side's player id is drawn at random for every new game: pin it so two loads of this save compare.
            save.live.playerId = "old-save";
            save.bloodline = new BloodlineRecord
            {
                familyName = "Merrow",
                currentId = pendingOffer ? 6 : 8,
                heirs = new List<HeirRecord>
                {
                    Old(1, -1, 1, "Aras", "Escaped", 5, "Galio"),
                    Old(2, 1, 2, "Selin", "Fell", 6),
                    Old(3, 1, 2, "Bora", "StayedHome"),
                    Old(4, 1, 2, "Cem", "StayedHome"),
                    Old(5, 2, 3, "Defne", "StayedHome"),
                    Old(6, 2, 3, "Ece", pendingOffer ? "Fell" : "Escaped", 9, "Hexmother"),
                },
            };
            if (pendingOffer)
            {
                save.bloodline.offer = new List<HeirRecord> { Old(7, 6, 4, "Ferda", "Alive"), Old(8, 6, 4, "Gaye", "Alive"), Old(9, 6, 4, "Halil", "Alive") };
            }
            else
            {
                save.bloodline.heirs.Add(Old(7, 6, 4, "Ferda", "StayedHome"));
                save.bloodline.heirs.Add(Old(8, 6, 4, "Gaye", "Alive"));
            }

            var body = new GearBodyRecord { heirId = 2, floor = 6 };
            body.items.Add(new GearItemRecord { baseId = Gear.GearCatalog.All[0].Id, rarity = "Rare" });
            save.gear.bodies.Add(body);
            return save;
        }

        [Test]
        public void An_old_save_loads_into_a_living_family_with_every_heir_and_fate_kept()
        {
            var family = new Progression(OldSave());
            var house = family.Bloodline;

            Assert.That(house.Current.Id, Is.EqualTo(8), "the current heir stays current");
            Assert.That(family.NeedsHeir, Is.False);
            foreach (var id in Enumerable.Range(1, 8)) Assert.That(house.Get(id).IsBlood, Is.True);
            Assert.That(house.Get(2).Fate, Is.EqualTo(HeirFate.Fell));
            Assert.That(house.Get(2).IsAlive, Is.False);
            Assert.That(house.Get(1).Fate, Is.EqualTo(HeirFate.Escaped), "the founder's escape is kept");
            Assert.That(house.Get(1).DiedOfAge, Is.True, "the founder is long dead of old age");
            Assert.That(house.Get(1).Story(), Does.Contain("Escaped from floor 5").And.Contain("Died of old age"));

            // Birth years from the generation: the youngest are twenty, their parents' generation in its forties.
            Assert.That(house.AgeOf(house.Get(8)), Is.EqualTo(FamilyMigration.YoungestAge));
            Assert.That(house.AgeOf(house.Get(5)), Is.InRange(40, 50));
            Assert.That(house.Get(5).IsAlive && house.Get(7).IsAlive && house.Get(8).IsAlive, Is.True, "the last generation or two stayed home alive");
            Assert.That(house.Candidates(), Has.Member(house.Get(7)).And.Member(house.Get(5)), "they are playable");
            Assert.That(house.Get(6).IsAlive, Is.True, "Ece escaped and came home");

            // Every child shows two parents: the spouses the old tree never had.
            foreach (var child in house.All.Where(p => p.HasParent))
            {
                var other = house.OtherParentOf(child);
                Assert.That(other, Is.Not.Null, child.Name);
                Assert.That(other.Kin, Is.EqualTo(Kin.MarriedIn));
                Assert.That(house.SpouseOf(house.ParentOf(child)), Is.SameAs(other));
                Assert.That(house.CheckSend(other), Is.EqualTo(SendCheck.NotOfTheBlood));
            }

            // Deeds and blood come from the old runs.
            Assert.That(house.Get(1).Seasons, Is.EqualTo(2));
            Assert.That(house.Get(6).Descents, Is.EqualTo(1));
            Assert.That(house.Get(2).BloodMight, Is.EqualTo(FamilyTuning.BloodPerProvenParent), "the founder was proven");
            Assert.That(family.BodyOf(2), Is.Not.Null, "gear left on the body keys by the same heir id");
        }

        [Test]
        public void An_old_save_with_children_on_offer_keeps_them_alive_and_asks_who_goes_down()
        {
            var family = new Progression(OldSave(pendingOffer: true));
            var house = family.Bloodline;
            Assert.That(house.PendingOffer, Is.Empty);
            Assert.That(family.NeedsHeir, Is.True);
            foreach (int id in new[] { 7, 8, 9 })
            {
                Assert.That(house.Get(id).IsAlive, Is.True);
                Assert.That(family.Candidates, Has.Member(house.Get(id)));
            }

            var chosen = family.SendDown(house.Get(9));
            Assert.That(house.Current, Is.SameAs(chosen));
            Assert.That(family.NeedsHeir, Is.False);
        }

        [Test]
        public void An_old_save_migrates_the_same_way_every_time_and_then_saves_as_a_living_family()
        {
            var a = new Progression(OldSave());
            var b = new Progression(OldSave());
            Assert.That(SaveTests.SaveText.Of(a.ToSaveData()), Is.EqualTo(SaveTests.SaveText.Of(b.ToSaveData())));
            var again = new Progression(a.ToSaveData());
            Assert.That(again.Bloodline.All.Count, Is.EqualTo(a.Bloodline.All.Count), "a migrated save is not migrated twice");
            Assert.That(SaveTests.SaveText.Of(again.ToSaveData()), Is.EqualTo(SaveTests.SaveText.Of(a.ToSaveData())));
        }
    }
}
