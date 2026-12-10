using System;
using System.Collections.Generic;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Rules;

namespace GaliosDen.Core.Model
{
    /// <summary>
    /// Everything a run needs to know about its hero, computed once before
    /// the run from class, genes, combos, manor, heirlooms, curses and mode
    /// (see <see cref="HeroProfileBuilder"/>). The hero, the challenges and
    /// the loot rules read only this, so a new gene or building never reaches
    /// into the fight code.
    /// <para>
    /// Scales are multipliers (1 is neutral); percents are whole percent for
    /// <c>IRandom.Percent</c>; HP shares are fractions of max HP. A field
    /// at its default changes nothing.
    /// </para>
    /// </summary>
    public sealed class HeroProfile
    {
        internal HeroProfile()
        {
        }

        // Who

        public string Name { get; internal set; } = "Hero";

        public HeroClassId Class { get; internal set; }

        /// <summary>Genes that apply in this mode; empty in Classic.</summary>
        public IReadOnlyList<GeneId> Genes { get; internal set; } = Array.Empty<GeneId>();

        /// <summary>Combos the genes form; their bonuses are already folded in.</summary>
        public IReadOnlyList<GeneComboId> Combos { get; internal set; } = Array.Empty<GeneComboId>();

        public Look Look { get; internal set; }

        /// <summary>Uniform scale of the hero model (Giant 1.3, Tiny 0.72).</summary>
        public double ModelScale { get; internal set; } = 1;

        /// <summary>
        /// Presentation-only genes: grey den, blur, a full-looking HP bar, no
        /// numbers, no labels, sway, silence. Rules and bots ignore them.
        /// </summary>
        public Perception Perception { get; internal set; }

        public bool Perceives(Perception flag) => flag != Perception.None && (Perception & flag) == flag;

        // Body

        public int MaxHp { get; internal set; } = Balance.BaseMaxHp;

        public int StartingHealthPotions { get; internal set; } = Balance.StartingHealthPotions;

        public int StartingRagePotions { get; internal set; }

        /// <summary>Flat attack added to both ends of the attack roll: the Forge's +3 per level.</summary>
        public int AttackBonus { get; internal set; }

        /// <summary>Focus pips already filled as the run starts (Keeper's Lantern 1).</summary>
        public int StartingFocus { get; internal set; }

        /// <summary>What the equipped gear adds, already folded into the fields above; for the hero card.</summary>
        public GearBonus Gear { get; internal set; } = GearBonus.None;

        // Damage dealt

        /// <summary>Multiplies counters, chain hits and abilities everywhere (Brute 1.3, Glass Cannon 2).</summary>
        public double OutgoingScale { get; internal set; } = 1;

        /// <summary>Late Bloomer and Early Riser: damage on floors before <see cref="GeneTuning.LateFloorsFrom"/>…</summary>
        public double EarlyFloorsOutgoingScale { get; internal set; } = 1;

        /// <summary>…and from that floor on.</summary>
        public double LateFloorsOutgoingScale { get; internal set; } = 1;

        /// <summary>Berserker: damage while under <see cref="GeneTuning.BerserkerBelowHp"/> of max HP.</summary>
        public double BerserkerOutgoingScale { get; internal set; } = 1;

        /// <summary>Last Stand: damage while under <see cref="GeneTuning.LastStandBelowHp"/> of max HP.</summary>
        public double LastStandOutgoingScale { get; internal set; } = 1;

        /// <summary>Multiplier of a Perfect slash (2; Virtuoso 2.5).</summary>
        public double ChainCritMultiplier { get; internal set; } = GeneTuning.ChainCritMultiplier;

        /// <summary>Gentle: a Perfect deals Good damage, on slashes and weak spots alike.</summary>
        public bool NeverCrits { get; internal set; }

        /// <summary>Echo Blade: share of a Perfect slash's damage its echo deals; 0 without it.</summary>
        public double EchoSlashScale { get; internal set; }

        /// <summary>Ember Blood: share of an attack roll a Perfect parry burns the attacker for; 0 without it.</summary>
        public double EmberBurnFraction { get; internal set; }

        /// <summary>Haunted: share of the enemy's max HP each ghost strike takes as an encounter starts; 0 without the gene.</summary>
        public double HauntStrikeFraction { get; internal set; }

        /// <summary>Ghost strikes per encounter: 1, or 2 with Medium; 0 without Haunted.</summary>
        public int HauntStrikes { get; internal set; }

        /// <summary>Name of the parent whose ghost follows a Haunted heir; null otherwise.</summary>
        public string GhostName { get; internal set; }

        /// <summary>The living family's might in percent (blood and veteran), already in max HP and damage dealt.</summary>
        public int Might { get; internal set; }
        /// <summary>Night Owl: damage on even floors…</summary>
        public double EvenFloorsOutgoingScale { get; internal set; } = 1;

        /// <summary>…and on odd floors.</summary>
        public double OddFloorsOutgoingScale { get; internal set; } = 1;

        /// <summary>Grudge: multiplier of the slash after a blow lands on the hero; 0 without it.</summary>
        public double GrudgeSlashScale { get; internal set; }

        /// <summary>Hiccups: every this-many-th slash is lost; 0 without it.</summary>
        public int HiccupEverySlashes { get; internal set; }

        /// <summary>Sleepwalker: attacks parried for the hero as each fight starts…</summary>
        public int SleepwalkParries { get; internal set; }

        /// <summary>…and slashes lost as each fight starts.</summary>
        public int SleepwalkMisses { get; internal set; }

        /// <summary>Pacifist: hero turns at the start of a fight whose slashes deal no damage.</summary>
        public int QuietTurns { get; internal set; }

        /// <summary>Pacifist: Focus every fight starts with, on top of <see cref="StartingFocus"/>.</summary>
        public int OpeningFocus { get; internal set; }

        /// <summary>Fanged: share of max HP every kill heals.</summary>
        public double KillHealFraction { get; internal set; }

        /// <summary>A score to settle: the foe ("The Hexmother") whose death this hero owes the family; null for none.</summary>
        public string ScoreFoe { get; internal set; }

        /// <summary>Damage multiplier against <see cref="ScoreFoe"/>.</summary>
        public double ScoreScale { get; internal set; } = 1;

        /// <summary>The multiplier against a foe of this name: <see cref="ScoreScale"/> for the one with a score, else 1.</summary>
        public double ScoreAgainst(string foe) => ScoreFoe != null && foe == ScoreFoe ? ScoreScale : 1;

        /// <summary>Every damage multiplier that applies on <paramref name="floor"/> at <paramref name="hpShare"/> of max HP.</summary>
        public double OutgoingScaleAt(int floor, double hpShare)
        {
            double scale = OutgoingScale * (floor >= GeneTuning.LateFloorsFrom ? LateFloorsOutgoingScale : EarlyFloorsOutgoingScale);
            scale *= floor % 2 == 0 ? EvenFloorsOutgoingScale : OddFloorsOutgoingScale;
            if (hpShare < GeneTuning.BerserkerBelowHp) scale *= BerserkerOutgoingScale;
            if (hpShare < GeneTuning.LastStandBelowHp) scale *= LastStandOutgoingScale;
            return scale;
        }

        // Damage taken

        /// <summary>Multiplies every hit the hero takes (Stonehide 0.8, Hothead 1.15, Gentle 0.75).</summary>
        public double IncomingScale { get; internal set; } = 1;

        /// <summary>Stubborn: damage taken while under <see cref="GeneTuning.StubbornBelowHp"/> of max HP.</summary>
        public double StubbornIncomingScale { get; internal set; } = 1;

        /// <summary>Thin-Skinned: chip damage, thorns and heavy slams, on top of <see cref="IncomingScale"/>.</summary>
        public double ChipThornHeavyScale { get; internal set; } = 1;

        /// <summary>Tiny and Sparrow: share of failed answers that whiff past the hero.</summary>
        public int WhiffPercent { get; internal set; }

        /// <summary>Thick Skull: share of the first blow of every fight that gets through.</summary>
        public double FirstBlowScale { get; internal set; } = 1;

        /// <summary>Stage Fright: the Perfect window against bosses and elites.</summary>
        public double BigFightPerfectScale { get; internal set; } = 1;

        public double IncomingScaleAt(double hpShare) =>
            IncomingScale * (hpShare < GeneTuning.StubbornBelowHp ? StubbornIncomingScale : 1);

        // Answers and Focus

        public AbilityId Ability { get; internal set; }

        /// <summary>Focus pips that light the ability (Prodigy one fewer).</summary>
        public int FocusNeeded { get; internal set; } = AbilityTuning.FocusNeeded;

        /// <summary>Showboat: Perfect answers give twice their Focus.</summary>
        public double PerfectFocusScale { get; internal set; } = 1;

        /// <summary>Showboat turns it off: Good answers give no Focus of their own.</summary>
        public bool GoodGivesFocus { get; internal set; } = true;

        /// <summary>Heavy Step: extra Focus from every parry.</summary>
        public int ParryFocusBonus { get; internal set; }

        /// <summary>Focus a parry earns: 2 Perfect, 1 Good, then Showboat and Heavy Step.</summary>
        public int FocusForParry(bool perfect)
        {
            int own = perfect
                ? (int)Math.Round(AbilityTuning.PerfectParryFocus * PerfectFocusScale)
                : GoodGivesFocus ? AbilityTuning.GoodParryFocus : 0;
            return own + ParryFocusBonus;
        }

        /// <summary>Focus a dodge earns: 1 when Perfect, doubled by Showboat.</summary>
        public int FocusForDodge(bool perfect) =>
            perfect ? (int)Math.Round(AbilityTuning.PerfectDodgeFocus * PerfectFocusScale) : 0;

        /// <summary>Beats in the hero's attack chain (Duelist 4, Brute 2, others 3).</summary>
        public int ChainBeats { get; internal set; } = 3;

        /// <summary>Multiplies each chain hit (Brute 1.5).</summary>
        public double ChainHitScale { get; internal set; } = 1;

        /// <summary>
        /// Windows and senses for every challenge, gene fields included
        /// (NeverFadeRings, ChainPerfectScale, DecoyChance, SlipChance). Meant
        /// to be read only; <see cref="TimingProfile.Clone"/> it before changing anything.
        /// </summary>
        public TimingProfile Timing { get; internal set; } = TimingProfile.Default;

        /// <summary>Steady Hands and Shaky Hands: the weak spot's radius, like <see cref="TimingProfile.TraceRadiusScale"/> for traces.</summary>
        public double WeakSpotRadiusScale { get; internal set; } = 1;

        /// <summary>Paranoid: every tell shows this many seconds earlier.</summary>
        public double TellLeadSeconds { get; internal set; }

        /// <summary>Bard and Perfect Pitch: the beat is always drawn as pips.</summary>
        public bool ShowBeatPips { get; internal set; }

        /// <summary>Scribe: a finished Sigil is always reflected.</summary>
        public bool SigilAlwaysReflects { get; internal set; }

        // The den's tempo and combos

        /// <summary>
        /// Tempo of every attack: curses (Swift Foes 1.15) times genes
        /// (Restless 1.15, Sleepy 0.9). Divide windups by it, multiply pattern speed.
        /// </summary>
        public double PatternSpeedScale { get; internal set; } = 1;

        /// <summary>Tempo of the event rooms: genes only (Restless, Sleepy).</summary>
        public double MinigameSpeedScale { get; internal set; } = 1;

        /// <summary>Cursed Blood: attacks added to both ends of every enemy combo.</summary>
        public int ComboLengthBonus { get; internal set; }

        /// <summary>Beast Friend: Rats and Birds throw one attack per combo.</summary>
        public bool BeastsThrowOneAttack { get; internal set; }

        // Potions and loot

        public double PotionHealScale { get; internal set; } = 1;

        /// <summary>Butterfingers: share of potions that slip and are wasted.</summary>
        public int PotionSlipPercent { get; internal set; }

        /// <summary>Multiplies the potion drop chance: genes and the Lean Times curse.</summary>
        public double PotionDropScale { get; internal set; } = 1;

        /// <summary>Glutton: most potions of each kind carried; 0 is no cap.</summary>
        public int PotionCap { get; internal set; }

        /// <summary>Glutton: gold per floor for every potion over the cap.</summary>
        public int CappedPotionGoldPerFloor { get; internal set; }

        /// <summary>Teetotaler: rage potions are never drunk…</summary>
        public bool NeverDrinksRage { get; internal set; }

        /// <summary>…and each one found becomes this much gold per floor.</summary>
        public int RagePotionGoldPerFloor { get; internal set; }

        /// <summary>Hypochondriac: a health potion drinks itself under this share of max HP; 0 is off.</summary>
        public double AutoDrinkBelowHp { get; internal set; }

        /// <summary>Hothead and Wildfire: extra charges from every rage potion.</summary>
        public int RageChargeBonus { get; internal set; }

        /// <summary>Lucky: how often a Gold Rat fills a slot.</summary>
        public double GoldRatScale { get; internal set; } = 1;

        /// <summary>Beast Friend: gold a Gold Rat drops.</summary>
        public double GoldRatRewardScale { get; internal set; } = 1;

        /// <summary>Treasure Nose: a Gold Rat appears once on every floor.</summary>
        public bool GoldRatEveryFloor { get; internal set; }

        /// <summary>Magpie and Collector: gold from kills, on top of <see cref="RunGoldScale"/>.</summary>
        public double KillGoldScale { get; internal set; } = 1;

        /// <summary>Gambler: chance in percent that a kill's gold is doubled rather than quartered; 0 without the gene.</summary>
        public int KillTossDoublePercent { get; internal set; }

        /// <summary>Loudmouth: multiplies the chance that the fourth slot holds an elite.</summary>
        public double EliteChanceScale { get; internal set; } = 1;

        /// <summary>Magpie: event rooms never give potions.</summary>
        public bool NoEventPotions { get; internal set; }

        /// <summary>Collector: multiplies the event room chance; pass it to the event schedule.</summary>
        public double EventRoomScale { get; internal set; } = 1;

        /// <summary>
        /// Multiplies all gold earned in the run: 1 + class, gene, combo, curse
        /// and Lantern percents added together, never below 0.
        /// </summary>
        public double RunGoldScale { get; internal set; } = 1;

        // Relics and once-per-run tricks

        /// <summary>Silver Tongue: may Bargain past a wounded boss…</summary>
        public bool CanBargain { get; internal set; }

        /// <summary>…for this share of carried gold (0.4; Charmer 0.25).</summary>
        public double BargainGoldShare { get; internal set; } = GeneTuning.BargainGoldShare;

        /// <summary>Gatekey: once per run, walk past a non-boss enemy.</summary>
        public bool HasGatekey { get; internal set; }

        /// <summary>Shade Cloak: once per run, a lethal hit leaves 1 HP.</summary>
        public bool HasShadeCloak { get; internal set; }

        /// <summary>Second Wind (the family's legacy): once per run, a killing blow leaves this share of max HP; 0 without it.</summary>
        public double SecondWindShare { get; internal set; }

        // Den Curses

        public IReadOnlyList<CurseId> Curses { get; internal set; } = Array.Empty<CurseId>();

        public double EnemyHpScale { get; internal set; } = 1;

        public double EnemyDamageScale { get; internal set; } = 1;

        /// <summary>The Elite Hunt mutator: every floor's fourth fight is an elite.</summary>
        public bool EliteEveryFloor { get; internal set; }

        /// <summary>No Rest: no event rooms this run.</summary>
        public bool NoEvents { get; internal set; }

        /// <summary>Phase a boss starts in: 1, or 2 under Restless Dead.</summary>
        public int BossStartPhase { get; internal set; } = 1;

        // The Pact of Damnation

        /// <summary>
        /// The pact sworn for this run (empty when none, or when the mode
        /// takes no pact). Its hero-side rules are folded into this profile
        /// already; the run and the duel read the den-side ones through
        /// <see cref="Meta.PactRules"/>.
        /// </summary>
        public Pact Pact { get; internal set; } = new Pact();

        /// <summary>The run's Blight level: the sworn pact's points.</summary>
        public int Blight => Pact.Blight;

        /// <summary>Tainted Blood's extra burden (its effects are folded in, its gold is not); null without one.</summary>
        public GeneId? PactBurden { get; internal set; }

        /// <summary>Stone Skin: share of a GOOD blow that lands, on top of the enemy's armor.</summary>
        public double GoodBlowScale { get; internal set; } = 1;

        /// <summary>
        /// A plain hero for tests, the simulator and the old loadout path: a
        /// Knight's body with no ability, genes, relics or curses.
        /// </summary>
        public static HeroProfile Basic(int maxHp, int healthPotions, int attackBonus)
        {
            if (maxHp <= 0) throw new ArgumentOutOfRangeException(nameof(maxHp));
            if (healthPotions < 0) throw new ArgumentOutOfRangeException(nameof(healthPotions));
            if (attackBonus < 0) throw new ArgumentOutOfRangeException(nameof(attackBonus));
            return new HeroProfile
            {
                Class = HeroClassId.Knight,
                Ability = AbilityId.None,
                MaxHp = maxHp,
                StartingHealthPotions = healthPotions,
                AttackBonus = attackBonus,
                Timing = new TimingProfile(),
            };
        }
    }
}
