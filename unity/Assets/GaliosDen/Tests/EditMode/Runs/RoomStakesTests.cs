using System;
using System.Linq;
using GaliosDen.Core.Minigames;
using GaliosDen.Core.Runs;
using NUnit.Framework;

namespace GaliosDen.Core.Tests
{
    /// <summary>An event room says what it pays and what it costs, in this floor's numbers, before the minigame starts.</summary>
    public class RoomStakesTests
    {
        [Test]
        public void Every_room_names_a_reward_and_a_failure()
        {
            foreach (var room in Enum.GetValues(typeof(MinigameId)).Cast<MinigameId>())
            {
                string stakes = RoomRewards.Stakes(room, 2, 100);
                Assert.That(stakes.Contains("Perfect") || stakes.Contains("All five") || stakes.Contains("Coins"), Is.True, room + ": " + stakes);
                Assert.That(stakes.Contains("Fail") || stakes.Contains("spike"), Is.True, room + ": " + stakes);
                Assert.That(stakes.Length, Is.LessThanOrEqualTo(72), room + ": fits two lines of the HUD hint");
                Assert.That(RoomRewards.Stakes(room, 40, 400).Length, Is.LessThanOrEqualTo(72), room + ": still fits deep down");
            }
        }

        [Test]
        public void The_numbers_match_what_the_room_pays_on_that_floor()
        {
            Assert.That(RoomRewards.Stakes(MinigameId.Lockpick, 2, 100), Is.EqualTo("Perfect: 80 gold and a potion. Good: 80 gold. Fail: -10 HP"));
            Assert.That(RoomRewards.Stakes(MinigameId.SpikeRun, 3, 150), Is.EqualTo("Coins: up to 120 gold, +60 with no hits. Each spike: -12 HP"));
            Assert.That(RoomRewards.Stakes(MinigameId.Temper, 5, 100), Is.EqualTo("Perfect: +6 attack. Good: +3 attack. Fail: nothing"));
            Assert.That(RoomRewards.Stakes(MinigameId.SkullCups, 2, 100), Is.EqualTo("Perfect: 160 gold. Good: 80 gold. Fail: nothing"));
            Assert.That(RoomRewards.Stakes(MinigameId.ChainHaul, 7, 100), Is.EqualTo("Perfect: +3 attack and a potion. Good: +1 attack. Fail: nothing"));
            Assert.That(RoomRewards.Stakes(MinigameId.DartHall, 10, 150), Is.EqualTo("Perfect: 500 gold, rage potion. Good: 500 gold. Fail: -6 HP a dart"));
        }
    }
}
