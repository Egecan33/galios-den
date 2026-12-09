using System;
using System.Collections.Generic;

namespace GaliosDen.Core.Lineage
{
    /// <summary>
    /// How the hero perceives the den. These genes change only presentation;
    /// the rules, the bots and the tests ignore them.
    /// </summary>
    [Flags]
    public enum Perception
    {
        None = 0,

        /// <summary>No beat or chant sounds.</summary>
        ToneDeaf = 1 << 0,

        /// <summary>The den is grey; shapes still tell attacks apart.</summary>
        Colorblind = 1 << 1,

        /// <summary>Tells appear only in the last 60% of a windup; the far hall is blurred.</summary>
        Nearsighted = 1 << 2,

        /// <summary>The HP bar always looks full; only the heartbeat speeds up.</summary>
        Optimist = 1 << 3,

        /// <summary>No damage numbers and no enemy HP bar.</summary>
        Squeamish = 1 << 4,

        /// <summary>No pattern labels: read the tell.</summary>
        Daydreamer = 1 << 5,

        /// <summary>The den sways and the strike line drifts.</summary>
        Seasick = 1 << 6,

        /// <summary>Some words on screen turn to gibberish, most of all where the player chooses.</summary>
        WordBlind = 1 << 7,

        /// <summary>The whole picture is drawn upside down, and touches are turned with it.</summary>
        Upturned = 1 << 8,
    }

    /// <summary>
    /// What a class passive, a gene, a gene combo or a curse does to the hero,
    /// written as data. The profile builder combines them with
    /// <see cref="Combine"/>, so a catalog row is the whole truth about an
    /// effect and no rule ever switches on a gene id.
    /// <para>
    /// Combining: scales multiply, bonuses add, chances and strengths take
    /// the largest, caps and costs take the smallest, flags are or-ed. Rows
    /// are written in the catalogs with object initialisers; outside this
    /// assembly a modifier is read-only.
    /// </para>
    /// </summary>
    public sealed class HeroModifier
    {
        public static readonly HeroModifier None = new HeroModifier();

        internal HeroModifier()
        {
        }

        // Scales: multiply.

        /// <summary>Max HP after all flat HP (Giant 1.4, Tiny 0.7, Mountain 1.2).</summary>
        public double MaxHpScale { get; internal set; } = 1;

        public double PerfectScale { get; internal set; } = 1;

        public double GoodScale { get; internal set; } = 1;

        /// <summary>The dodge window (Knight 1.25, Lightfoot 1.4, Heavy Step 0.75).</summary>
        public double DodgeWindowScale { get; internal set; } = 1;

        /// <summary>The slash chain's Perfect window only (Perfect Pitch 1.25).</summary>
        public double ChainPerfectScale { get; internal set; } = 1;

        /// <summary>Time limit of Sigil, Chant and the Rune Door (Bookworm 1.4).</summary>
        public double ExtraTimeScale { get; internal set; } = 1;

        /// <summary>Trace and weak-spot radii (Steady Hands 1.4, Shaky Hands 0.7).</summary>
        public double TargetRadiusScale { get; internal set; } = 1;

        /// <summary>All damage the hero deals: counters, slashes, finishers, abilities.</summary>
        public double OutgoingScale { get; internal set; } = 1;

        /// <summary>All damage the hero takes.</summary>
        public double IncomingScale { get; internal set; } = 1;

        /// <summary>Damage dealt on floors before <see cref="GeneTuning.LateFloorsFrom"/>.</summary>
        public double EarlyFloorsOutgoingScale { get; internal set; } = 1;

        /// <summary>Damage dealt from <see cref="GeneTuning.LateFloorsFrom"/> on.</summary>
        public double LateFloorsOutgoingScale { get; internal set; } = 1;

        /// <summary>Stubborn: damage taken while under <see cref="GeneTuning.StubbornBelowHp"/>.</summary>
        public double StubbornIncomingScale { get; internal set; } = 1;

        /// <summary>Berserker: damage dealt while under <see cref="GeneTuning.BerserkerBelowHp"/>.</summary>
        public double BerserkerOutgoingScale { get; internal set; } = 1;

        /// <summary>Last Stand combo: damage dealt while under <see cref="GeneTuning.LastStandBelowHp"/>.</summary>
        public double LastStandOutgoingScale { get; internal set; } = 1;

        /// <summary>Thin-Skinned: chip damage, thorns and heavy slams.</summary>
        public double ChipThornHeavyScale { get; internal set; } = 1;

        public double PotionHealScale { get; internal set; } = 1;

        public double PotionDropScale { get; internal set; } = 1;

        /// <summary>How often a Gold Rat fills a slot (Lucky 2).</summary>
        public double GoldRatScale { get; internal set; } = 1;

        /// <summary>Gold a Gold Rat drops (Beast Friend 2).</summary>
        public double GoldRatRewardScale { get; internal set; } = 1;

        /// <summary>Gold from kills (Magpie 1.5, Collector 0.8).</summary>
        public double KillGoldScale { get; internal set; } = 1;

        /// <summary>How often a floor holds an event room (Collector 2).</summary>
        public double EventRoomScale { get; internal set; } = 1;

        /// <summary>Tempo of everything, enemies and rooms (Restless 1.15, Sleepy 0.9). Above 1 is faster.</summary>
        public double WorldSpeedScale { get; internal set; } = 1;

        /// <summary>Focus from a Perfect answer (Showboat 2).</summary>
        public double PerfectFocusScale { get; internal set; } = 1;

        /// <summary>Thick Skull: share of the first blow of every fight that gets through.</summary>
        public double FirstBlowScale { get; internal set; } = 1;

        /// <summary>Stage Fright: the Perfect window against bosses and elites.</summary>
        public double BigFightPerfectScale { get; internal set; } = 1;

        /// <summary>Night Owl: damage dealt on even floors…</summary>
        public double EvenFloorsOutgoingScale { get; internal set; } = 1;

        /// <summary>…and on odd floors.</summary>
        public double OddFloorsOutgoingScale { get; internal set; } = 1;

        /// <summary>Loudmouth: how often the fourth slot holds an elite.</summary>
        public double EliteChanceScale { get; internal set; } = 1;

        // Bonuses: add.

        /// <summary>Gold from everything in the run, in percent. Burdens pay, a few quirks cost.</summary>
        public int RunGoldPercent { get; internal set; }

        public int BonusHealthPotions { get; internal set; }

        public int StartingRagePotions { get; internal set; }

        public int RageChargeBonus { get; internal set; }

        /// <summary>Prodigy: Focus pips the ability needs fewer.</summary>
        public int FocusDiscount { get; internal set; }

        /// <summary>Heavy Step: extra Focus from every parry.</summary>
        public int ParryFocusBonus { get; internal set; }

        /// <summary>Cursed Blood: extra attacks in every enemy combo.</summary>
        public int ComboLengthBonus { get; internal set; }

        /// <summary>Paranoid: tells show this much earlier, in seconds.</summary>
        public double TellLeadSeconds { get; internal set; }

        // Chances and strengths: the largest wins.

        /// <summary>Share of failed answers that whiff past the hero (Tiny 25, Sparrow 35).</summary>
        public int WhiffPercent { get; internal set; }

        /// <summary>Share of potions that slip and are wasted (Butterfingers 25).</summary>
        public int PotionSlipPercent { get; internal set; }

        /// <summary>Chance a slash slips whatever the timing (Clumsy 0.10).</summary>
        public double SlashSlipChance { get; internal set; }

        /// <summary>Chance of a decoy ring per ring attack (Paranoid 0.15).</summary>
        public double DecoyChance { get; internal set; }

        /// <summary>Share of the enemy's max HP the parent's ghost takes per strike (Haunted 0.15).</summary>
        public double HauntStrikeFraction { get; internal set; }

        /// <summary>Ghost strikes as each encounter starts (Haunted 1, Medium 2).</summary>
        public int HauntStrikes { get; internal set; }

        /// <summary>Ember Blood: share of an attack roll each Perfect parry burns the attacker for.</summary>
        public double EmberBurnFraction { get; internal set; }

        /// <summary>Echo Blade: share of a Perfect slash's damage its echo deals.</summary>
        public double EchoSlashScale { get; internal set; }

        /// <summary>Hypochondriac: a health potion drinks itself under this HP share; 0 is off.</summary>
        public double AutoDrinkBelowHp { get; internal set; }

        /// <summary>Glutton: gold per floor for each potion over the cap.</summary>
        public int CappedPotionGoldPerFloor { get; internal set; }

        /// <summary>Teetotaler: gold per floor for each rage potion found.</summary>
        public int RagePotionGoldPerFloor { get; internal set; }

        /// <summary>Multiplier of a Perfect slash (2, Virtuoso 2.5).</summary>
        public double ChainCritMultiplier { get; internal set; } = GeneTuning.ChainCritMultiplier;

        /// <summary>Grudge: multiplier of the slash after a blow lands on the hero (2, Blood Feud 3); 0 without it.</summary>
        public double GrudgeSlashScale { get; internal set; }

        /// <summary>Hiccups: every this-many-th slash is lost; 0 without it.</summary>
        public int HiccupEverySlashes { get; internal set; }

        /// <summary>Sleepwalker: attacks parried for the hero as each fight starts (1, Dreamwalker 2).</summary>
        public int SleepwalkParries { get; internal set; }

        /// <summary>Sleepwalker: slashes lost as each fight starts.</summary>
        public int SleepwalkMisses { get; internal set; }

        /// <summary>Pacifist: hero turns at the start of a fight whose slashes deal no damage.</summary>
        public int QuietTurns { get; internal set; }

        /// <summary>Pacifist: Focus every fight starts with (2, Saint: a full bar).</summary>
        public int OpeningFocus { get; internal set; }

        /// <summary>Fanged: share of max HP every kill heals.</summary>
        public double KillHealFraction { get; internal set; }

        /// <summary>Gambler: chance in percent that a kill's gold is doubled rather than quartered (50, High Roller 65); 0 without it.</summary>
        public int KillTossDoublePercent { get; internal set; }

        // Caps and costs: the smallest wins.

        /// <summary>Glutton: most potions of each kind carried; 0 is no cap.</summary>
        public int PotionCap { get; internal set; }

        /// <summary>Share of carried gold a Bargain costs (0.4, Charmer 0.25).</summary>
        public double BargainGoldShare { get; internal set; } = GeneTuning.BargainGoldShare;

        // Flags: any one is enough.

        public Perception Perception { get; internal set; }

        /// <summary>Every ring fades halfway (Night-Blind, the Fog curse).</summary>
        public bool FadeRings { get; internal set; }

        /// <summary>Rings never fade, Shadow strikes included (Ghost-Touched). Wins over every fade.</summary>
        public bool NeverFadeRings { get; internal set; }

        public bool MirrorSwipes { get; internal set; }

        public bool CanBargain { get; internal set; }

        /// <summary>The beat is always drawn as pips (Bard, Perfect Pitch).</summary>
        public bool ShowsBeat { get; internal set; }

        /// <summary>Teetotaler: rage potions are never drunk.</summary>
        public bool NeverDrinksRage { get; internal set; }

        /// <summary>Magpie: event rooms never give potions.</summary>
        public bool NoEventPotions { get; internal set; }

        /// <summary>Gentle: a Perfect deals Good damage.</summary>
        public bool NeverCrits { get; internal set; }

        /// <summary>Showboat: Good answers give no Focus.</summary>
        public bool GoodGivesNoFocus { get; internal set; }

        /// <summary>Beast Friend: Rats and Birds throw one attack per combo.</summary>
        public bool BeastsThrowOneAttack { get; internal set; }

        /// <summary>Treasure Nose: a Gold Rat appears once on every floor.</summary>
        public bool GoldRatEveryFloor { get; internal set; }

        /// <summary>Scribe: a finished Sigil is always reflected.</summary>
        public bool SigilAlwaysReflects { get; internal set; }

        /// <summary>A copy to adjust while building a catalog row; rows themselves never change.</summary>
        internal HeroModifier Clone() => (HeroModifier)MemberwiseClone();

        /// <summary>Folds modifiers by the rules above. The order does not matter.</summary>
        public static HeroModifier Combine(IEnumerable<HeroModifier> parts)
        {
            if (parts == null) throw new ArgumentNullException(nameof(parts));
            var sum = new HeroModifier();
            foreach (var m in parts)
            {
                if (m == null) continue;
                sum.MaxHpScale *= m.MaxHpScale;
                sum.PerfectScale *= m.PerfectScale;
                sum.GoodScale *= m.GoodScale;
                sum.DodgeWindowScale *= m.DodgeWindowScale;
                sum.ChainPerfectScale *= m.ChainPerfectScale;
                sum.ExtraTimeScale *= m.ExtraTimeScale;
                sum.TargetRadiusScale *= m.TargetRadiusScale;
                sum.OutgoingScale *= m.OutgoingScale;
                sum.IncomingScale *= m.IncomingScale;
                sum.EarlyFloorsOutgoingScale *= m.EarlyFloorsOutgoingScale;
                sum.LateFloorsOutgoingScale *= m.LateFloorsOutgoingScale;
                sum.StubbornIncomingScale *= m.StubbornIncomingScale;
                sum.BerserkerOutgoingScale *= m.BerserkerOutgoingScale;
                sum.LastStandOutgoingScale *= m.LastStandOutgoingScale;
                sum.ChipThornHeavyScale *= m.ChipThornHeavyScale;
                sum.PotionHealScale *= m.PotionHealScale;
                sum.PotionDropScale *= m.PotionDropScale;
                sum.GoldRatScale *= m.GoldRatScale;
                sum.GoldRatRewardScale *= m.GoldRatRewardScale;
                sum.KillGoldScale *= m.KillGoldScale;
                sum.EventRoomScale *= m.EventRoomScale;
                sum.WorldSpeedScale *= m.WorldSpeedScale;
                sum.PerfectFocusScale *= m.PerfectFocusScale;
                sum.FirstBlowScale *= m.FirstBlowScale;
                sum.BigFightPerfectScale *= m.BigFightPerfectScale;
                sum.EvenFloorsOutgoingScale *= m.EvenFloorsOutgoingScale;
                sum.OddFloorsOutgoingScale *= m.OddFloorsOutgoingScale;
                sum.EliteChanceScale *= m.EliteChanceScale;

                sum.RunGoldPercent += m.RunGoldPercent;
                sum.BonusHealthPotions += m.BonusHealthPotions;
                sum.StartingRagePotions += m.StartingRagePotions;
                sum.RageChargeBonus += m.RageChargeBonus;
                sum.FocusDiscount += m.FocusDiscount;
                sum.ParryFocusBonus += m.ParryFocusBonus;
                sum.ComboLengthBonus += m.ComboLengthBonus;
                sum.TellLeadSeconds += m.TellLeadSeconds;

                sum.WhiffPercent = Math.Max(sum.WhiffPercent, m.WhiffPercent);
                sum.PotionSlipPercent = Math.Max(sum.PotionSlipPercent, m.PotionSlipPercent);
                sum.SlashSlipChance = Math.Max(sum.SlashSlipChance, m.SlashSlipChance);
                sum.DecoyChance = Math.Max(sum.DecoyChance, m.DecoyChance);
                sum.HauntStrikeFraction = Math.Max(sum.HauntStrikeFraction, m.HauntStrikeFraction);
                sum.HauntStrikes = Math.Max(sum.HauntStrikes, m.HauntStrikes);
                sum.EmberBurnFraction = Math.Max(sum.EmberBurnFraction, m.EmberBurnFraction);
                sum.EchoSlashScale = Math.Max(sum.EchoSlashScale, m.EchoSlashScale);
                sum.AutoDrinkBelowHp = Math.Max(sum.AutoDrinkBelowHp, m.AutoDrinkBelowHp);
                sum.CappedPotionGoldPerFloor = Math.Max(sum.CappedPotionGoldPerFloor, m.CappedPotionGoldPerFloor);
                sum.RagePotionGoldPerFloor = Math.Max(sum.RagePotionGoldPerFloor, m.RagePotionGoldPerFloor);
                sum.ChainCritMultiplier = Math.Max(sum.ChainCritMultiplier, m.ChainCritMultiplier);
                sum.GrudgeSlashScale = Math.Max(sum.GrudgeSlashScale, m.GrudgeSlashScale);
                sum.HiccupEverySlashes = Math.Max(sum.HiccupEverySlashes, m.HiccupEverySlashes);
                sum.SleepwalkParries = Math.Max(sum.SleepwalkParries, m.SleepwalkParries);
                sum.SleepwalkMisses = Math.Max(sum.SleepwalkMisses, m.SleepwalkMisses);
                sum.QuietTurns = Math.Max(sum.QuietTurns, m.QuietTurns);
                sum.OpeningFocus = Math.Max(sum.OpeningFocus, m.OpeningFocus);
                sum.KillHealFraction = Math.Max(sum.KillHealFraction, m.KillHealFraction);
                sum.KillTossDoublePercent = Math.Max(sum.KillTossDoublePercent, m.KillTossDoublePercent);

                if (m.PotionCap > 0) sum.PotionCap = sum.PotionCap == 0 ? m.PotionCap : Math.Min(sum.PotionCap, m.PotionCap);
                sum.BargainGoldShare = Math.Min(sum.BargainGoldShare, m.BargainGoldShare);

                sum.Perception |= m.Perception;
                sum.FadeRings |= m.FadeRings;
                sum.NeverFadeRings |= m.NeverFadeRings;
                sum.MirrorSwipes |= m.MirrorSwipes;
                sum.CanBargain |= m.CanBargain;
                sum.ShowsBeat |= m.ShowsBeat;
                sum.NeverDrinksRage |= m.NeverDrinksRage;
                sum.NoEventPotions |= m.NoEventPotions;
                sum.NeverCrits |= m.NeverCrits;
                sum.GoodGivesNoFocus |= m.GoodGivesNoFocus;
                sum.BeastsThrowOneAttack |= m.BeastsThrowOneAttack;
                sum.GoldRatEveryFloor |= m.GoldRatEveryFloor;
                sum.SigilAlwaysReflects |= m.SigilAlwaysReflects;
            }

            return sum;
        }

        public static HeroModifier Combine(params HeroModifier[] parts) => Combine((IEnumerable<HeroModifier>)parts);
    }
}
