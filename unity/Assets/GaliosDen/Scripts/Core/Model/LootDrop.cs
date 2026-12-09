using GaliosDen.Core.Gear;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Rules;

namespace GaliosDen.Core.Model
{
    /// <summary>What a defeated enemy leaves behind, besides gold.</summary>
    public readonly struct LootDrop
    {
        public LootDrop(int gold, bool healthPotion, bool ragePotion, GearItem gear = null)
        {
            Gold = gold;
            HealthPotion = healthPotion;
            RagePotion = ragePotion;
            Gear = gear;
        }

        /// <summary>A piece of gear this kill dropped (its <see cref="GearItem.Rarity"/> is for the drop banner), or null.</summary>
        public GearItem Gear { get; }

        public bool HasGear => Gear != null;

        /// <summary>The same drop with a piece of gear.</summary>
        public LootDrop WithGear(GearItem gear) => new LootDrop(Gold, HealthPotion, RagePotion, gear);

        public int Gold { get; }

        public bool HealthPotion { get; }

        public bool RagePotion { get; }

        public bool HasPotion => HealthPotion || RagePotion;

        /// <summary>Health first, then rage, each rolled independently (see GAME_RULES.md).</summary>
        public static LootDrop Roll(Enemy enemy, int depth, IRandom random)
        {
            bool health = random.Percent(Balance.HealthPotionDropPercent(depth));
            bool rage = random.Percent(Balance.RagePotionDropPercent);
            return new LootDrop(enemy.GoldReward, health, rage);
        }
    }
}
