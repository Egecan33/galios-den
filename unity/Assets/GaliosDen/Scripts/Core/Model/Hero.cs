using System;
using GaliosDen.Core.Lineage;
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

        /// <summary>The same hero as a profile: a plain Knight's body with the sword's attack.</summary>
        public HeroProfile ToProfile() => HeroProfile.Basic(MaxHp, StartingHealthPotions, SwordLevel * Balance.SwordAttackPerLevel);
    }

    public enum PotionRefusal
    {
        None,
        NoPotion,
        FullHealth,
        RunOver,

        /// <summary>Teetotaler: rage is never drunk.</summary>
        NeverDrinks,
    }

    public readonly struct PotionResult
    {
        private PotionResult(bool accepted, int amount, PotionRefusal refusal, bool slipped)
        {
            Accepted = accepted;
            Amount = amount;
            Refusal = refusal;
            Slipped = slipped;
        }

        /// <summary>The potion was used up: drunk, or slipped out of Butterfingers' hands.</summary>
        public bool Accepted { get; }

        /// <summary>HP healed for a health potion, rage charges gained for a rage potion; 0 when it slipped.</summary>
        public int Amount { get; }

        public PotionRefusal Refusal { get; }

        /// <summary>Butterfingers: the flask slipped and was wasted.</summary>
        public bool Slipped { get; }

        public static PotionResult Drank(int amount) => new PotionResult(true, amount, PotionRefusal.None, false);

        public static PotionResult Slip() => new PotionResult(true, 0, PotionRefusal.None, true);

        public static PotionResult Refused(PotionRefusal why) => new PotionResult(false, 0, why, false);
    }

    /// <summary>
    /// The hero inside one run: HP, potions, rage, Focus and the once-per-run
    /// tricks. Everything it needs to know comes from its <see cref="HeroProfile"/>.
    /// </summary>
    public sealed class Hero
    {
        /// <summary>The first edition's hero: a plain Knight with the sword's attack.</summary>
        public Hero(HeroLoadout loadout)
            : this(loadout.ToProfile())
        {
            SwordLevel = loadout.SwordLevel;
        }

        public Hero(HeroProfile profile)
        {
            Profile = profile ?? throw new ArgumentNullException(nameof(profile));
            MaxHp = profile.MaxHp;
            Hp = profile.MaxHp;
            HealthPotions = profile.StartingHealthPotions;
            RagePotions = profile.NeverDrinksRage ? 0 : profile.StartingRagePotions;
            AttackBonus = profile.AttackBonus;
            Focus = Math.Min(profile.StartingFocus, profile.FocusNeeded);
        }

        public HeroProfile Profile { get; }

        public int MaxHp { get; }

        public int Hp { get; private set; }

        public int HealthPotions { get; private set; }

        public int RagePotions { get; private set; }

        public int RageCharges { get; private set; }

        /// <summary>The first edition's sword level; 0 for a hero built from a profile.</summary>
        public int SwordLevel { get; }

        /// <summary>Flat attack on both ends of the roll: the Forge, plus Temper rooms won this run.</summary>
        public int AttackBonus { get; private set; }

        /// <summary>Focus pips filled, 0 to <see cref="FocusNeeded"/>.</summary>
        public int Focus { get; private set; }

        public int FocusNeeded => Profile.FocusNeeded;

        /// <summary>The class ability can be used on the hero's turn.</summary>
        public bool AbilityReady => Profile.Ability != AbilityId.None && Focus >= FocusNeeded && !(Profile.Ability == AbilityId.Bulwark && BulwarkRaised);

        /// <summary>Bulwark was raised in this fight: it comes once per fight.</summary>
        public bool BulwarkRaised { get; private set; }

        /// <summary>Bulwark: failed answers left that deal no damage.</summary>
        public int BulwarkBlocks { get; private set; }

        /// <summary>Riposte: the next hero blow that lands deals 4x.</summary>
        public bool RiposteReady { get; private set; }

        /// <summary>Lullaby: enemy attacks left that play at 70% speed.</summary>
        public int LullabyAttacks { get; private set; }

        /// <summary>Shade Cloak: the lethal hit it turns aside, once per run.</summary>
        public bool ShadeCloakUsed { get; private set; }

        /// <summary>Second Wind: the killing blow it turned aside, once per run.</summary>
        public bool SecondWindUsed { get; internal set; }

        public bool IsDead => Hp <= 0;

        public bool IsRaging => RageCharges > 0;

        public float HpFraction => (float)Hp / MaxHp;

        public double HpShare => (double)Hp / MaxHp;

        public int RollAttack(IRandom random, int depth) =>
            random.Range(Balance.BaseAttackMin + AttackBonus, Balance.HeroAttackMax(depth, 0) + AttackBonus);

        /// <summary>Spends one rage charge if there is one; returns the damage multiplier.</summary>
        public int ConsumeRage()
        {
            if (RageCharges <= 0) return 1;
            RageCharges--;
            return Balance.RageMultiplier;
        }

        /// <summary>
        /// Takes a hit and returns the HP lost. A Shade Cloak turns the first lethal one into
        /// 1 HP left, even for an heir who stood at 1 (a broken vow leaves one there); the Second Wind turns one aside for free: the heir stands at its share of
        /// max HP, or where they stood if that was higher.
        /// </summary>
        public int TakeDamage(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            if (amount >= Hp && Hp > 0 && Profile.HasShadeCloak && !ShadeCloakUsed)
            {
                ShadeCloakUsed = true;
                int cut = Hp - 1;
                Hp = 1;
                return cut;
            }

            if (amount >= Hp && Profile.SecondWindShare > 0 && !SecondWindUsed)
            {
                SecondWindUsed = true;
                int left = Math.Max(1, (int)Math.Round(MaxHp * Profile.SecondWindShare, MidpointRounding.AwayFromZero));
                Hp = Math.Max(Hp, left);
                return 0;
            }

            int applied = Math.Min(amount, Hp);
            Hp -= applied;
            return applied;
        }

        public void Heal(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            Hp = Math.Min(MaxHp, Hp + amount);
        }

        /// <summary>
        /// Drinks a health potion. With <paramref name="random"/>, Butterfingers
        /// may drop it; <paramref name="healScale"/> is the den's scale on
        /// <see cref="Balance.HealAmount"/>.
        /// </summary>
        public PotionResult DrinkHealthPotion(int depth, IRandom random = null, double healScale = 1)
        {
            if (HealthPotions <= 0) return PotionResult.Refused(PotionRefusal.NoPotion);
            if (Hp >= MaxHp) return PotionResult.Refused(PotionRefusal.FullHealth);

            HealthPotions--;
            if (random != null && Profile.PotionSlipPercent > 0 && random.Percent(Profile.PotionSlipPercent)) return PotionResult.Slip();

            int heal = Math.Max(1, (int)Math.Round(Balance.HealAmount(depth) * healScale * Profile.PotionHealScale, MidpointRounding.AwayFromZero));
            int healed = Math.Min(heal, MaxHp - Hp);
            Hp += healed;
            return PotionResult.Drank(healed);
        }

        public PotionResult DrinkRagePotion()
        {
            if (Profile.NeverDrinksRage) return PotionResult.Refused(PotionRefusal.NeverDrinks);
            if (RagePotions <= 0) return PotionResult.Refused(PotionRefusal.NoPotion);
            RagePotions--;
            int charges = Balance.RageChargesPerPotion + Profile.RageChargeBonus;
            RageCharges += charges;
            return PotionResult.Drank(charges);
        }

        /// <summary>The first edition's loot: a potion of each kind it holds, no caps.</summary>
        public void Collect(LootDrop loot)
        {
            if (loot.HealthPotion) HealthPotions++;
            if (loot.RagePotion) RagePotions++;
        }

        /// <summary>Takes a health potion found in the run; false when Glutton's belt is full.</summary>
        public bool TryAddHealthPotion()
        {
            if (Profile.PotionCap > 0 && HealthPotions >= Profile.PotionCap) return false;
            HealthPotions++;
            return true;
        }

        /// <summary>Takes a rage potion found in the run; false for a Teetotaler or a full Glutton.</summary>
        public bool TryAddRagePotion()
        {
            if (Profile.NeverDrinksRage) return false;
            if (Profile.PotionCap > 0 && RagePotions >= Profile.PotionCap) return false;
            RagePotions++;
            return true;
        }

        public void AddAttack(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            AttackBonus += amount;
        }

        /// <summary>Fills Focus pips, never past the ability's need. Returns pips actually added.</summary>
        public int AddFocus(int pips)
        {
            if (pips <= 0) return 0;
            int before = Focus;
            Focus = Math.Min(FocusNeeded, Focus + pips);
            return Focus - before;
        }

        /// <summary>Spends the Focus for the class ability and arms what it leaves behind.</summary>
        internal void SpendFocusFor(AbilityId ability)
        {
            Focus = Math.Max(0, Focus - FocusNeeded);
            switch (ability)
            {
                case AbilityId.Bulwark:
                    BulwarkBlocks = Math.Max(BulwarkBlocks, AbilityTuning.BulwarkBlocks);
                    BulwarkRaised = true;
                    break;
                case AbilityId.Riposte: RiposteReady = true; break;
                case AbilityId.Lullaby: LullabyAttacks = Math.Max(LullabyAttacks, AbilityTuning.LullabyAttacks); break;
            }
        }

        /// <summary>
        /// Focus and what an ability armed last for one fight: a new fight
        /// starts with the profile's starting pips (Keeper's Lantern) and
        /// nothing armed.
        /// </summary>
        internal void StartFight()
        {
            Focus = Math.Min(Profile.StartingFocus, FocusNeeded);
            BulwarkBlocks = 0;
            BulwarkRaised = false;
            RiposteReady = false;
            LullabyAttacks = 0;
        }

        /// <summary>Gives back a rage charge taken for a turn that never happened.</summary>
        internal void RefundRage() => RageCharges++;

        /// <summary>A saved descent continues: the hero as it was at the safe point (see <see cref="Runs.RunSnapshot"/>).</summary>
        internal void Restore(int hp, int healthPotions, int ragePotions, int rageCharges, int attackBonus, int focus,
            bool bulwarkRaised, int bulwarkBlocks, bool riposteReady, int lullabyAttacks, bool shadeCloakUsed)
        {
            Hp = Math.Max(1, Math.Min(MaxHp, hp));
            HealthPotions = Math.Max(0, healthPotions);
            RagePotions = Math.Max(0, ragePotions);
            RageCharges = Math.Max(0, rageCharges);
            AttackBonus = attackBonus;
            Focus = Math.Max(0, Math.Min(FocusNeeded, focus));
            BulwarkRaised = bulwarkRaised;
            BulwarkBlocks = Math.Max(0, bulwarkBlocks);
            RiposteReady = riposteReady;
            LullabyAttacks = Math.Max(0, lullabyAttacks);
            ShadeCloakUsed = shadeCloakUsed;
        }

        internal bool UseBulwark()
        {
            if (BulwarkBlocks <= 0) return false;
            BulwarkBlocks--;
            return true;
        }

        internal bool UseRiposte()
        {
            if (!RiposteReady) return false;
            RiposteReady = false;
            return true;
        }

        internal bool UseLullaby()
        {
            if (LullabyAttacks <= 0) return false;
            LullabyAttacks--;
            return true;
        }
    }
}
