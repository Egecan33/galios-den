using System;
using GaliosDen.Core.Randomness;
using GaliosDen.Core.Rules;

namespace GaliosDen.Core.Model
{
    /// <summary>What the hero brings into a run; built from meta upgrades.</summary>
    public readonly struct HeroLoadout
    {
        public HeroLoadout(int maxHp, int startingHealthPotions, int swordLevel)
        {
            if (maxHp <= 0) throw new ArgumentOutOfRangeException(nameof(maxHp));
            if (startingHealthPotions < 0) throw new ArgumentOutOfRangeException(nameof(startingHealthPotions));
            if (swordLevel < 0) throw new ArgumentOutOfRangeException(nameof(swordLevel));
            MaxHp = maxHp;
            StartingHealthPotions = startingHealthPotions;
            SwordLevel = swordLevel;
        }

        public static HeroLoadout Default => new HeroLoadout(Balance.BaseMaxHp, Balance.StartingHealthPotions, 0);

        public int MaxHp { get; }

        public int StartingHealthPotions { get; }

        public int SwordLevel { get; }
    }

    public enum PotionRefusal
    {
        None,
        NoPotion,
        FullHealth,
        RunOver,
    }

    public readonly struct PotionResult
    {
        private PotionResult(bool accepted, int amount, PotionRefusal refusal)
        {
            Accepted = accepted;
            Amount = amount;
            Refusal = refusal;
        }

        public bool Accepted { get; }

        /// <summary>HP healed for a health potion, rage charges gained for a rage potion.</summary>
        public int Amount { get; }

        public PotionRefusal Refusal { get; }

        public static PotionResult Drank(int amount) => new PotionResult(true, amount, PotionRefusal.None);

        public static PotionResult Refused(PotionRefusal why) => new PotionResult(false, 0, why);
    }

    public sealed class Hero
    {
        public Hero(HeroLoadout loadout)
        {
            MaxHp = loadout.MaxHp;
            Hp = loadout.MaxHp;
            HealthPotions = loadout.StartingHealthPotions;
            SwordLevel = loadout.SwordLevel;
        }

        public int MaxHp { get; }

        public int Hp { get; private set; }

        public int HealthPotions { get; private set; }

        public int RagePotions { get; private set; }

        public int RageCharges { get; private set; }

        public int SwordLevel { get; }

        public bool IsDead => Hp <= 0;

        public bool IsRaging => RageCharges > 0;

        public float HpFraction => (float)Hp / MaxHp;

        public int RollAttack(IRandom random, int depth) =>
            random.Range(Balance.HeroAttackMin(SwordLevel), Balance.HeroAttackMax(depth, SwordLevel));

        /// <summary>Spends one rage charge if there is one; returns the damage multiplier.</summary>
        public int ConsumeRage()
        {
            if (RageCharges <= 0) return 1;
            RageCharges--;
            return Balance.RageMultiplier;
        }

        public int TakeDamage(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            int applied = Math.Min(amount, Hp);
            Hp -= applied;
            return applied;
        }

        public PotionResult DrinkHealthPotion(int depth)
        {
            if (HealthPotions <= 0) return PotionResult.Refused(PotionRefusal.NoPotion);
            if (Hp >= MaxHp) return PotionResult.Refused(PotionRefusal.FullHealth);

            int healed = Math.Min(Balance.HealAmount(depth), MaxHp - Hp);
            Hp += healed;
            HealthPotions--;
            return PotionResult.Drank(healed);
        }

        public PotionResult DrinkRagePotion()
        {
            if (RagePotions <= 0) return PotionResult.Refused(PotionRefusal.NoPotion);
            RagePotions--;
            RageCharges += Balance.RageChargesPerPotion;
            return PotionResult.Drank(Balance.RageChargesPerPotion);
        }

        public void Collect(LootDrop loot)
        {
            if (loot.HealthPotion) HealthPotions++;
            if (loot.RagePotion) RagePotions++;
        }
    }
}
