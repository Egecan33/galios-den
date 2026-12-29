using GaliosDen.Core.Live;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Runs;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>When two saves are the same house (no question asked), and what of a device stays its own.</summary>
    public sealed class HouseMatchTests
    {
        private static Progression Played()
        {
            var family = Progression.NewGame(new SeededRandom(11), "en");
            family.Clock = FixedClock.On(2026, 12, 9);
            family.RenameHouse("Hartwell");
            family.Live.Refresh();
            family.Record(new RunReport { Outcome = RunOutcome.Fallen, Floor = 3, GoldCarried = 200, KillerName = "Bone Hound" });
            family.OfferChildren(new SeededRandom(3));
            family.ChooseHeir(0);
            return family;
        }

        private static bool Same(Progression here, SaveData there) =>
            SaveTests.SaveText.Of(HouseMatch.Settled(here, there)) == SaveTests.SaveText.Of(HouseMatch.Settled(here, here.ToSaveData()));

        [Test]
        public void A_new_day_and_another_devices_settings_do_not_make_another_house()
        {
            var here = Played();
            var there = new Progression(here.ToSaveData()) { Clock = FixedClock.On(2026, 12, 9) };
            Assert.That(Same(here, there.ToSaveData()), Is.True);

            ((FixedClock)there.Clock).AddDays(40);
            there.Live.Refresh();
            there.Muted = true;
            there.MusicVolume = 20;
            there.Tips = false;
            there.OnlineNoticeSeen = true;
            there.MarkLearned(LessonCatalog.All[3]);
            Assert.That(SaveTests.SaveText.Of(there.ToSaveData()), Is.Not.EqualTo(SaveTests.SaveText.Of(here.ToSaveData())), "the saves themselves differ");
            Assert.That(Same(here, there.ToSaveData()), Is.True);
        }

        [Test]
        public void A_descent_a_purchase_or_a_new_name_does()
        {
            var here = Played();

            var there = new Progression(here.ToSaveData());
            there.Record(new RunReport { Outcome = RunOutcome.Fallen, Floor = 1, KillerName = "Bone Hound" });
            Assert.That(Same(here, there.ToSaveData()), Is.False, "a descent without a coin");

            there = new Progression(here.ToSaveData());
            there.RenameHouse("Demir");
            Assert.That(Same(here, there.ToSaveData()), Is.False);

            var richer = here.ToSaveData();
            richer.wallet += 1;
            Assert.That(Same(here, richer), Is.False);
        }

        [Test]
        public void Looking_changes_nothing_here()
        {
            var here = Played();
            string before = SaveTests.SaveText.Of(here.ToSaveData());
            HouseMatch.Settled(here, Progression.NewGame(new SeededRandom(5)).ToSaveData());
            Assert.That(SaveTests.SaveText.Of(here.ToSaveData()), Is.EqualTo(before));
        }

        [Test]
        public void Online_switched_off_stays_off_when_another_house_moves_in_and_when_all_is_erased()
        {
            var here = Played();
            here.OnlineBoards = false;
            here.Restore(Progression.NewGame(new SeededRandom(5)).ToSaveData());
            Assert.That(here.OnlineBoards, Is.False);
            here.StartOver(new SeededRandom(6));
            Assert.That(here.OnlineBoards, Is.False);

            var on = Played();
            on.Restore(here.ToSaveData());
            Assert.That(on.OnlineBoards, Is.True, "and a house never brings its switch along");
        }
    }
}
