using System;
using System.Collections.Generic;

namespace GaliosDen.Core.Lineage
{
    /// <summary>The three kinds of gene, which set how rare a gene is and whether it pays gold.</summary>
    public enum GeneKind
    {
        /// <summary>Pure upside, rare.</summary>
        Gift,

        /// <summary>Makes a run harder and pays for it in run gold.</summary>
        Burden,

        /// <summary>Trades one thing for another.</summary>
        Quirk,
    }

    /// <summary>Two genes named together: an exclusion pair or the genes of a combo.</summary>
    public readonly struct GenePair
    {
        public GenePair(GeneId first, GeneId second)
        {
            if (first == second) throw new ArgumentException("A pair needs two different genes.", nameof(second));
            First = first;
            Second = second;
        }

        public GeneId First { get; }

        public GeneId Second { get; }

        public bool Has(GeneId gene) => First == gene || Second == gene;

        /// <summary>The other gene of the pair; only meaningful when <see cref="Has"/> is true.</summary>
        public GeneId Other(GeneId gene) => gene == First ? Second : First;

        public override string ToString() => $"{First}/{Second}";
    }

    /// <summary>One row of the gene tables in unity/DESIGN.md.</summary>
    public sealed class GeneInfo
    {
        internal GeneInfo(
            GeneId id,
            GeneKind kind,
            string name,
            string epithet,
            string effectText,
            string lookText,
            HeroModifier effects,
            double modelScale = 1,
            bool viewOnly = false,
            bool needsParent = false,
            bool rare = false)
        {
            if (modelScale <= 0) throw new ArgumentOutOfRangeException(nameof(modelScale));
            Id = id;
            Kind = kind;
            Name = name;
            Epithet = epithet;
            EffectText = effectText;
            LookText = lookText;
            Effects = effects ?? HeroModifier.None;
            ModelScale = modelScale;
            IsViewOnly = viewOnly;
            NeedsParent = needsParent;
            IsRare = rare;
        }

        public GeneId Id { get; }

        public GeneKind Kind { get; }

        public string Name { get; }

        /// <summary>What the heir is called by: "the Eagle-Eyed". The first gene names the heir.</summary>
        public string Epithet { get; }

        public string EffectText { get; }

        /// <summary>How the gene shows on the model, for the heir card and the codex; empty when it does not show.</summary>
        public string LookText { get; }

        /// <summary>The effect as numbers, folded into the hero profile.</summary>
        public HeroModifier Effects { get; }

        /// <summary>Run gold the gene adds (Burdens) or costs (Sleepy, Hoarder), in percent.</summary>
        public int GoldBonusPercent => Effects.RunGoldPercent;

        /// <summary>Relative chance to be rolled, from the kind: Gift 1, Burden 2, Quirk 2.5.</summary>
        public double RarityWeight => IsRare ? GeneTuning.RareTickets / (double)GeneTuning.TicketsPerWeight : GeneCatalog.WeightOf(Kind);

        /// <summary>The heavy senses (a blur over everything, gibberish words, the world upside down) are rare rolls.</summary>
        public bool IsRare { get; }

        /// <summary>The weight in whole tickets, which is what the generator draws.</summary>
        public int Tickets => (int)Math.Round(RarityWeight * GeneTuning.TicketsPerWeight);

        /// <summary>Uniform scale of the hero model: Giant 1.3, Tiny 0.72.</summary>
        public double ModelScale { get; }

        /// <summary>
        /// The effect changes only how the den is drawn or heard (Tone-Deaf,
        /// Colorblind…). The rules, the bots and the simulator ignore it.
        /// </summary>
        public bool IsViewOnly { get; }

        /// <summary>Haunted: the gene is the parent's ghost, so an heir without a parent cannot carry it.</summary>
        public bool NeedsParent { get; }

        /// <summary>Genes that never share a body with this one.</summary>
        public IReadOnlyList<GeneId> Excludes => GeneCatalog.ExcludedBy(Id);
    }

    /// <summary>
    /// The genes of unity/DESIGN.md (the first fifty, then the later ten), indexed by <see cref="GeneId"/>.
    /// Effects are data (<see cref="HeroModifier"/>); a gene whose effect is a
    /// rule rather than a stat sets a field the fight reads, never an id check.
    /// </summary>
    public static class GeneCatalog
    {
        private static readonly GenePair[] Exclusions =
        {
            new GenePair(GeneId.Giant, GeneId.Tiny),
            new GenePair(GeneId.Sleepy, GeneId.Restless),
            new GenePair(GeneId.EarlyRiser, GeneId.LateBloomer),
            new GenePair(GeneId.Lightfoot, GeneId.HeavyStep),
            new GenePair(GeneId.SteadyHands, GeneId.ShakyHands),
            new GenePair(GeneId.Hothead, GeneId.Teetotaler),
        };

        private static readonly GeneInfo[] Genes =
        {
            // Gifts
            Gift(GeneId.EagleEye, "Eagle Eye", "the Eagle-Eyed",
                "Perfect window +40%", "Golden eyes, feather in the headgear",
                new HeroModifier { PerfectScale = 1.4 }),
            Gift(GeneId.IronGut, "Iron Gut", "the Iron-Gutted",
                "Health potions heal +50%; one extra starting health potion", "Wide belt, rounder body",
                new HeroModifier { PotionHealScale = 1.5, BonusHealthPotions = 1 }),
            Gift(GeneId.Lucky, "Lucky", "the Lucky",
                "Potion drops x1.5, Gold Rats twice as common", "Four-leaf charm",
                new HeroModifier { PotionDropScale = 1.5, GoldRatScale = 2 }),
            Gift(GeneId.Stonehide, "Stonehide", "the Stonehide",
                "Takes 10% less damage", "Grey stony patches",
                new HeroModifier { IncomingScale = 0.9 }),
            Gift(GeneId.SilverTongue, "Silver Tongue", "the Silver-Tongued",
                "Once per boss, under 50% HP: Bargain, pay 40% of carried gold and the boss lets you pass", "Fancy collar, earring",
                new HeroModifier { CanBargain = true }),
            new GeneInfo(GeneId.Haunted, GeneKind.Gift, "Haunted", "the Haunted",
                "The parent's ghost strikes for 15% of the enemy's max HP as each encounter starts", "Small ghost of the parent",
                new HeroModifier { HauntStrikeFraction = GeneTuning.HauntStrikeFraction, HauntStrikes = 1 },
                needsParent: true),
            Gift(GeneId.Lightfoot, "Lightfoot", "the Lightfoot",
                "Dodge window +40%", "Soft boots, light step",
                new HeroModifier { DodgeWindowScale = 1.4 }),
            Gift(GeneId.Bookworm, "Bookworm", "the Bookworm",
                "Sigil, Chant and Rune Door get 25% more time", "Book on the belt, ink-stained fingers",
                new HeroModifier { ExtraTimeScale = 1.25 }),
            Gift(GeneId.PerfectPitch, "Perfect Pitch", "the Pitch-Perfect",
                "Beat pips always shown; slash-chain Perfect window +25%", "Tiny bell earring",
                new HeroModifier { ShowsBeat = true, ChainPerfectScale = 1.25 }),
            Gift(GeneId.BeastFriend, "Beast Friend", "the Beast-Friend",
                "Rats and Birds only ever throw one attack per combo; Gold Rats drop double", "A pet rat on the shoulder",
                new HeroModifier { BeastsThrowOneAttack = true, GoldRatRewardScale = 2 }),
            Gift(GeneId.EmberBlood, "Ember Blood", "the Ember-Blooded",
                "Every Perfect parry scorches the attacker for half an attack roll", "Glowing veins, ember eyes",
                new HeroModifier { EmberBurnFraction = GeneTuning.EmberBurnFraction }),
            Gift(GeneId.Prodigy, "Prodigy", "the Prodigy",
                "The class ability needs one Focus pip less", "Bright sash, star pin",
                new HeroModifier { FocusDiscount = 1 }),
            Gift(GeneId.EchoBlade, "Echo Blade", "the Echo Blade",
                "Every Perfect slash repeats as an echo for half damage", "Blade leaves an afterimage",
                new HeroModifier { EchoSlashScale = GeneTuning.EchoSlashScale }),
            Gift(GeneId.SteadyHands, "Steady Hands", "the Steady-Handed",
                "Trace and weak-spot radii +40%", "Calm, leather gloves",
                new HeroModifier { TargetRadiusScale = 1.4 }),
            Gift(GeneId.Stubborn, "Stubborn", "the Stubborn",
                "Under 65% HP, takes 40% less damage", "Headband, set jaw",
                new HeroModifier { StubbornIncomingScale = 0.6 }),

            // Burdens
            View(GeneId.ToneDeaf, "Tone-Deaf", "the Tone-Deaf",
                "Everything sounds muffled the whole descent, and there are no beat or chant sounds", "Earmuffs", Perception.ToneDeaf, 25),
            Burden(GeneId.NightBlind, "Night-Blind", "the Night-Blind",
                "Every ring fades halfway, and the edges of the world stay dark the whole descent", "Squint, lantern on the belt",
                new HeroModifier { FadeRings = true, RunGoldPercent = 45 }),
            Burden(GeneId.Butterfingers, "Butterfingers", "the Butterfingered",
                "Potions slip 25% of the time; potion drops x1.6", "Bandaged hands",
                new HeroModifier { PotionSlipPercent = GeneTuning.ButterfingersSlipPercent, PotionDropScale = 1.6, RunGoldPercent = 10 }),
            Burden(GeneId.MirrorHanded, "Mirror-Handed", "the Mirror-Handed",
                "Swipes and slash arrows are mirrored", "Gear on the other side",
                new HeroModifier { MirrorSwipes = true, RunGoldPercent = 20 }),
            View(GeneId.Colorblind, "Colorblind", "the Colorblind",
                "Everything is grey the whole descent; shapes still tell attacks apart (spiked ring = heavy, striped bar = charge)", "",
                Perception.Colorblind, 20),
            View(GeneId.Nearsighted, "Nearsighted", "the Nearsighted",
                "Rare. Everything is blurred the whole descent, and rings, arrows and markers appear only in the last 60% of a windup", "Thick round glasses",
                Perception.Nearsighted, 40, rare: true),
            View(GeneId.Optimist, "Optimist", "the Optimist",
                "Your HP bar always looks full; only the heart beats faster when you are low", "Big grin",
                Perception.Optimist, 25),
            View(GeneId.Squeamish, "Squeamish", "the Squeamish",
                "No damage numbers and no enemy HP bar", "Pale, hand over the mouth when hit",
                Perception.Squeamish, 15),
            Burden(GeneId.Clumsy, "Clumsy", "the Clumsy",
                "10% of slashes slip, whatever the timing", "Bandage on the forehead",
                new HeroModifier { SlashSlipChance = GeneTuning.ClumsySlipChance, RunGoldPercent = 15 }),
            View(GeneId.Daydreamer, "Daydreamer", "the Daydreamer",
                "No pattern labels (TAP, SWIPE…): read the tell", "Head in the clouds: tiny cloud puff",
                Perception.Daydreamer, 20),
            View(GeneId.Seasick, "Seasick", "the Seasick",
                "The den sways gently the whole descent and the strike line drifts", "Green-tinted face",
                Perception.Seasick, 20),
            Burden(GeneId.CursedBlood, "Cursed Blood", "the Cursed",
                "Enemy combos can run one attack longer", "Dark veins",
                new HeroModifier { ComboLengthBonus = 1, RunGoldPercent = 60 }),
            Burden(GeneId.ThinSkinned, "Thin-Skinned", "the Thin-Skinned",
                "Chip damage, thorns and heavy slams hurt 1.5x as much", "Pink, sunburnt look",
                new HeroModifier { ChipThornHeavyScale = 1.5, RunGoldPercent = 30 }),
            Burden(GeneId.ShakyHands, "Shaky Hands", "the Shaky",
                "Trace and weak-spot radii -20%", "Trembling hands",
                new HeroModifier { TargetRadiusScale = 0.8, RunGoldPercent = 35 }),
            Burden(GeneId.Restless, "Restless", "the Restless",
                "Everything is 5% faster", "Fidgeting idle",
                new HeroModifier { WorldSpeedScale = 1.05, RunGoldPercent = 80 }),

            // Quirks
            new GeneInfo(GeneId.Giant, GeneKind.Quirk, "Giant", "the Giant",
                "Max HP +15%, Good and dodge windows -20%", "Scale 1.35 from the feet, heavier build",
                new HeroModifier { MaxHpScale = 1.15, GoodScale = 0.8, DodgeWindowScale = 0.8 },
                modelScale: 1.3),
            new GeneInfo(GeneId.Tiny, GeneKind.Quirk, "Tiny", "the Tiny",
                "Max HP -15%; 25% of failed answers whiff past you", "Scale 0.65 from the feet, big head",
                new HeroModifier { MaxHpScale = 0.85, WhiffPercent = GeneTuning.TinyWhiffPercent },
                modelScale: 0.72),
            Quirk(GeneId.GlassCannon, "Glass Cannon", "the Glass Cannon",
                "Max HP -15%, all damage dealt x2", "Crystal shoulders, pale skin",
                new HeroModifier { MaxHpScale = 0.85, OutgoingScale = 2 }),
            Quirk(GeneId.OldSoul, "Old Soul", "the Old Soul",
                "Max HP -8%, Perfect window +25%, Good window +15%", "Grey hair, long beard, slight hunch",
                new HeroModifier { MaxHpScale = 0.92, PerfectScale = 1.25, GoodScale = 1.15 }),
            Quirk(GeneId.Hothead, "Hothead", "the Hothead",
                "Starts with a rage potion, rage gives +2 charges, takes 8% more damage", "Red skin, steam puffs",
                new HeroModifier { StartingRagePotions = 1, RageChargeBonus = 2, IncomingScale = 1.08 }),
            Quirk(GeneId.Sleepy, "Sleepy", "the Sleepy",
                "Everything is 3% slower; run gold -15%", "Tilted head, drooping plume, drifting Zs; yawns in idle",
                new HeroModifier { WorldSpeedScale = 0.97, RunGoldPercent = -15 }),
            Quirk(GeneId.HeavyStep, "Heavy Step", "the Heavy-Footed",
                "Dodge window -25%; every parry gives one extra Focus", "Big iron boots",
                new HeroModifier { DodgeWindowScale = 0.75, ParryFocusBonus = 1 }),
            Quirk(GeneId.Berserker, "Berserker", "the Berserker",
                "Under 50% HP, damage +50%; potions heal 20% less", "Scars, wild hair",
                new HeroModifier { BerserkerOutgoingScale = 1.5, PotionHealScale = 0.8 }),
            Quirk(GeneId.Glutton, "Glutton", "the Glutton",
                "Potions heal +100%, but you carry at most 3 of each; extras turn into gold", "Drumstick on the belt",
                new HeroModifier
                {
                    PotionHealScale = 2,
                    PotionCap = GeneTuning.GluttonPotionCap,
                    CappedPotionGoldPerFloor = GeneTuning.GluttonPotionGoldPerFloor,
                }),
            Quirk(GeneId.Teetotaler, "Teetotaler", "the Sober",
                "Never drinks rage; each rage potion found becomes 12 x floor gold", "Water flask",
                new HeroModifier { NeverDrinksRage = true, RagePotionGoldPerFloor = GeneTuning.TeetotalerPotionGoldPerFloor }),
            Quirk(GeneId.Hypochondriac, "Hypochondriac", "the Worrier",
                "A health potion drinks itself when HP falls under 30%; potion drops +20%", "Scarf, pill pouch",
                new HeroModifier { AutoDrinkBelowHp = GeneTuning.HypochondriacBelowHp, PotionDropScale = 1.2 }),
            Quirk(GeneId.Magpie, "Magpie", "the Magpie",
                "Kill gold +15%; event rooms never give potions", "Shiny trinkets",
                new HeroModifier { KillGoldScale = 1.15, NoEventPotions = true }),
            Quirk(GeneId.Paranoid, "Paranoid", "the Paranoid",
                "Every tell shows 0.15 s earlier, but decoy rings appear now and then (tapping one is a Whiff)", "Darting eyes",
                new HeroModifier { TellLeadSeconds = GeneTuning.ParanoidTellLeadSeconds, DecoyChance = GeneTuning.ParanoidDecoyChance }),
            Quirk(GeneId.GhostTouched, "Ghost-Touched", "the Ghost-Touched",
                "Rings never fade: Shadow strikes stay visible; potions heal 15% less", "Pale glow",
                new HeroModifier { NeverFadeRings = true, PotionHealScale = 0.85 }),
            Quirk(GeneId.Collector, "Collector", "the Collector",
                "Event rooms twice as common; kill gold -10%", "Satchel of curios",
                new HeroModifier { EventRoomScale = 2, KillGoldScale = 0.9 }),
            Quirk(GeneId.LateBloomer, "Late Bloomer", "the Late Bloomer",
                "Damage -10% on floors 1-6, +30% from floor 7", "Sprout pin",
                new HeroModifier { EarlyFloorsOutgoingScale = 0.9, LateFloorsOutgoingScale = 1.3 }),
            Quirk(GeneId.EarlyRiser, "Early Riser", "the Early Riser",
                "Damage +15% on floors 1-6, -15% from floor 7", "Rooster feather",
                new HeroModifier { EarlyFloorsOutgoingScale = 1.15, LateFloorsOutgoingScale = 0.85 }),
            Quirk(GeneId.Hoarder, "Hoarder", "the Hoarder",
                "Starts with 2 extra health potions; run gold -15%", "Huge backpack",
                new HeroModifier { BonusHealthPotions = 2, RunGoldPercent = -15 }),
            Quirk(GeneId.Showboat, "Showboat", "the Showboat",
                "Perfect answers give double Focus, Good answers give none", "Flashy cape",
                new HeroModifier { PerfectFocusScale = 2, GoodGivesNoFocus = true }),
            Quirk(GeneId.Gentle, "Gentle", "the Gentle",
                "You never crit (Perfect deals Good damage), enemies hit 25% softer", "Flower behind the ear",
                new HeroModifier { NeverCrits = true, IncomingScale = 0.75 }),

            // Later genes (51-60)
            Gift(GeneId.ThickSkull, "Thick Skull", "the Thick-Skulled",
                "The first blow you take in every fight is halved", "Dented pot helm",
                new HeroModifier { FirstBlowScale = GeneTuning.ThickSkullFirstBlowScale }),
            Gift(GeneId.Grudge, "Grudge", "the Grudge-Bearer",
                "After a blow lands on you, your next slash deals double", "Scowl, red war paint",
                new HeroModifier { GrudgeSlashScale = GeneTuning.GrudgeSlashScale }),
            Burden(GeneId.Hiccups, "Hiccups", "the Hiccuper",
                "Every fourth slash is hiccuped away", "Puffed cheeks, a hic bubble",
                new HeroModifier { HiccupEverySlashes = GeneTuning.HiccupEverySlashes, RunGoldPercent = 20 }),
            Burden(GeneId.StageFright, "Stage Fright", "the Stage-Struck",
                "Against bosses and elites the Perfect window is 30% smaller", "Pale, sweat drops",
                new HeroModifier { BigFightPerfectScale = GeneTuning.StageFrightPerfectScale, RunGoldPercent = 30 }),
            Quirk(GeneId.Sleepwalker, "Sleepwalker", "the Sleepwalker",
                "The first attack of every fight is parried for you; your first slash of every fight misses", "Nightcap, shut eyes",
                new HeroModifier { SleepwalkParries = GeneTuning.SleepwalkParries, SleepwalkMisses = GeneTuning.SleepwalkMisses }),
            Quirk(GeneId.Pacifist, "Pacifist", "the Pacifist",
                "Slashes deal no damage on your first turn of a fight; every fight starts with 2 Focus", "White feather, open hands",
                new HeroModifier { QuietTurns = GeneTuning.PacifistQuietTurns, OpeningFocus = GeneTuning.PacifistOpeningFocus }),
            Quirk(GeneId.NightOwl, "Night Owl", "the Night Owl",
                "Damage +25% on even floors, -15% on odd floors", "Wide ringed eyes, owl feather",
                new HeroModifier { EvenFloorsOutgoingScale = GeneTuning.NightOwlEvenFloorsScale, OddFloorsOutgoingScale = GeneTuning.NightOwlOddFloorsScale }),
            Quirk(GeneId.Fanged, "Fanged", "the Fanged",
                "Every kill heals 8% of max HP; potions heal 30% less", "Pale, small fangs",
                new HeroModifier { KillHealFraction = GeneTuning.FangedKillHealFraction, PotionHealScale = 0.7 }),
            Quirk(GeneId.Gambler, "Gambler", "the Gambler",
                "Every kill pays double or a quarter, even odds", "Dice on the belt",
                new HeroModifier { KillTossDoublePercent = GeneTuning.GamblerDoublePercent }),
            Quirk(GeneId.Loudmouth, "Loudmouth", "the Loudmouth",
                "Elites are twice as likely on the fourth slot", "Horn on the belt",
                new HeroModifier { EliteChanceScale = GeneTuning.LoudmouthEliteScale }),

            // The rare senses (61-62)
            View(GeneId.WordBlind, "Word-Blind", "the Word-Blind",
                "Rare. Words turn to gibberish the whole descent, most of all where you choose. Numbers stay", "Book held upside down",
                Perception.WordBlind, 45, rare: true),
            View(GeneId.TopsyTurvy, "Topsy-Turvy", "the Topsy-Turvy",
                "Rare. The whole world is upside down, the whole descent. Turning the phone turns it back", "Hair standing on end",
                Perception.Upturned, 50, rare: true),
        };

        public static IReadOnlyList<GeneInfo> All => Genes;

        /// <summary>The six pairs that never meet in one heir.</summary>
        public static IReadOnlyList<GenePair> ExclusionPairs => Exclusions;

        public static GeneInfo Get(GeneId id)
        {
            int index = (int)id;
            if (index < 0 || index >= Genes.Length) throw new ArgumentOutOfRangeException(nameof(id), id, null);
            return Genes[index];
        }

        public static double WeightOf(GeneKind kind)
        {
            switch (kind)
            {
                case GeneKind.Gift: return GeneTuning.GiftWeight;
                case GeneKind.Burden: return GeneTuning.BurdenWeight;
                case GeneKind.Quirk: return GeneTuning.QuirkWeight;
                default: throw new ArgumentOutOfRangeException(nameof(kind), kind, null);
            }
        }

        /// <summary>The genes that never share a body with <paramref name="gene"/>.</summary>
        public static IReadOnlyList<GeneId> ExcludedBy(GeneId gene)
        {
            var excluded = new List<GeneId>(1);
            foreach (var pair in Exclusions)
            {
                if (pair.Has(gene)) excluded.Add(pair.Other(gene));
            }

            return excluded;
        }

        /// <summary>True when two different genes may share a body. Exclusions work both ways.</summary>
        public static bool Compatible(GeneId a, GeneId b)
        {
            if (a == b) return false;
            foreach (var pair in Exclusions)
            {
                if (pair.Has(a) && pair.Other(a) == b) return false;
            }

            return true;
        }

        /// <summary>True when <paramref name="gene"/> may join <paramref name="genes"/> on an heir.</summary>
        public static bool CanJoin(GeneId gene, IReadOnlyList<GeneId> genes, bool hasParent)
        {
            if (Get(gene).NeedsParent && !hasParent) return false;
            for (int i = 0; i < genes.Count; i++)
            {
                if (!Compatible(gene, genes[i])) return false;
            }

            return true;
        }

        private static GeneInfo Gift(GeneId id, string name, string epithet, string effect, string look, HeroModifier effects) =>
            new GeneInfo(id, GeneKind.Gift, name, epithet, effect, look, effects);

        private static GeneInfo Burden(GeneId id, string name, string epithet, string effect, string look, HeroModifier effects) =>
            new GeneInfo(id, GeneKind.Burden, name, epithet, effect, look, effects);

        private static GeneInfo Quirk(GeneId id, string name, string epithet, string effect, string look, HeroModifier effects) =>
            new GeneInfo(id, GeneKind.Quirk, name, epithet, effect, look, effects);

        /// <summary>A Burden that changes only presentation and pays its gold.</summary>
        private static GeneInfo View(GeneId id, string name, string epithet, string effect, string look, Perception perception, int gold, bool rare = false) =>
            new GeneInfo(id, GeneKind.Burden, name, epithet, effect, look,
                new HeroModifier { Perception = perception, RunGoldPercent = gold }, viewOnly: true, rare: rare);
    }

    /// <summary>A named combo: two genes in one heir and the bonus they give together.</summary>
    public sealed class GeneComboInfo
    {
        internal GeneComboInfo(GeneComboId id, string name, GenePair genes, string bonusText, HeroModifier effects)
        {
            Id = id;
            Name = name;
            Genes = genes;
            BonusText = bonusText;
            Effects = effects ?? HeroModifier.None;
        }

        public GeneComboId Id { get; }

        public string Name { get; }

        public GenePair Genes { get; }

        public string BonusText { get; }

        /// <summary>Added on top of the two genes' own effects.</summary>
        public HeroModifier Effects { get; }

        public bool IsFormedBy(IReadOnlyCollection<GeneId> genes) => Contains(genes, Genes.First) && Contains(genes, Genes.Second);

        private static bool Contains(IReadOnlyCollection<GeneId> genes, GeneId gene)
        {
            foreach (var g in genes)
            {
                if (g == gene) return true;
            }

            return false;
        }
    }

    /// <summary>
    /// The gene combos of unity/DESIGN.md. A combo is found, never
    /// rolled: it forms whenever its two genes meet in one heir.
    /// </summary>
    public static class GeneComboCatalog
    {
        private static readonly GeneComboInfo[] Combos =
        {
            new GeneComboInfo(GeneComboId.Mountain, "Mountain", new GenePair(GeneId.Giant, GeneId.Glutton),
                "+20% more max HP", new HeroModifier { MaxHpScale = 1.2 }),
            new GeneComboInfo(GeneComboId.Sparrow, "Sparrow", new GenePair(GeneId.Tiny, GeneId.Lightfoot),
                "Dodge window +20% more, and failed answers whiff past 30% of the time",
                new HeroModifier { DodgeWindowScale = 1.2, WhiffPercent = GeneTuning.SparrowWhiffPercent }),
            new GeneComboInfo(GeneComboId.Virtuoso, "Virtuoso", new GenePair(GeneId.EagleEye, GeneId.PerfectPitch),
                "Perfect slashes deal 2.5x instead of 2x", new HeroModifier { ChainCritMultiplier = GeneTuning.VirtuosoCritMultiplier }),
            new GeneComboInfo(GeneComboId.SecondSight, "Second Sight", new GenePair(GeneId.NightBlind, GeneId.GhostTouched),
                "Rings never fade, and Night-Blind's gold stays",
                // Ghost-Touched already wins over the fade and burdens never lose their gold;
                // the combo names that pairing and makes the never-fade explicit.
                new HeroModifier { NeverFadeRings = true }),
            new GeneComboInfo(GeneComboId.LostInFog, "Lost in Fog", new GenePair(GeneId.Colorblind, GeneId.Daydreamer),
                "+20% more gold", new HeroModifier { RunGoldPercent = 20 }),
            new GeneComboInfo(GeneComboId.Wildfire, "Wildfire", new GenePair(GeneId.Hothead, GeneId.Berserker),
                "Rage potions give 2 more charges", new HeroModifier { RageChargeBonus = 2 }),
            new GeneComboInfo(GeneComboId.Elder, "Elder", new GenePair(GeneId.OldSoul, GeneId.Sleepy),
                "Perfect and Good windows +10% more", new HeroModifier { PerfectScale = 1.1, GoodScale = 1.1 }),
            new GeneComboInfo(GeneComboId.LastStand, "Last Stand", new GenePair(GeneId.GlassCannon, GeneId.Stubborn),
                "Under 25% HP, damage x3", new HeroModifier { LastStandOutgoingScale = 3 }),
            new GeneComboInfo(GeneComboId.Medium, "Medium", new GenePair(GeneId.Haunted, GeneId.GhostTouched),
                "The ghost strikes twice", new HeroModifier { HauntStrikes = GeneTuning.MediumHauntStrikes }),
            new GeneComboInfo(GeneComboId.TreasureNose, "Treasure Nose", new GenePair(GeneId.Lucky, GeneId.Magpie),
                "A Gold Rat appears once on every floor", new HeroModifier { GoldRatEveryFloor = true }),
            new GeneComboInfo(GeneComboId.Charmer, "Charmer", new GenePair(GeneId.SilverTongue, GeneId.Optimist),
                "Bargains cost 25% instead of 40%", new HeroModifier { BargainGoldShare = GeneTuning.CharmerBargainGoldShare }),
            new GeneComboInfo(GeneComboId.Scribe, "Scribe", new GenePair(GeneId.Bookworm, GeneId.SteadyHands),
                "A finished Sigil is always reflected", new HeroModifier { SigilAlwaysReflects = true }),

            // Later combos
            new GeneComboInfo(GeneComboId.Dreamwalker, "Dreamwalker", new GenePair(GeneId.Sleepwalker, GeneId.Sleepy),
                "Two attacks of every fight are parried for you", new HeroModifier { SleepwalkParries = GeneTuning.DreamwalkerParries }),
            new GeneComboInfo(GeneComboId.BloodFeud, "Blood Feud", new GenePair(GeneId.Grudge, GeneId.Hothead),
                "The grudge slash deals triple", new HeroModifier { GrudgeSlashScale = GeneTuning.BloodFeudSlashScale }),
            new GeneComboInfo(GeneComboId.HighRoller, "High Roller", new GenePair(GeneId.Gambler, GeneId.Lucky),
                "The toss lands on double 65% of the time", new HeroModifier { KillTossDoublePercent = GeneTuning.HighRollerDoublePercent }),
            new GeneComboInfo(GeneComboId.Saint, "Saint", new GenePair(GeneId.Pacifist, GeneId.Gentle),
                "Fights start with a full Focus bar", new HeroModifier { OpeningFocus = GeneTuning.SaintOpeningFocus }),
        };

        public static IReadOnlyList<GeneComboInfo> All => Combos;

        public static GeneComboInfo Get(GeneComboId id)
        {
            int index = (int)id;
            if (index < 0 || index >= Combos.Length) throw new ArgumentOutOfRangeException(nameof(id), id, null);
            return Combos[index];
        }

        /// <summary>Every combo the genes form, in catalog order. Three genes can form two combos.</summary>
        public static IReadOnlyList<GeneComboId> CombosFor(IReadOnlyCollection<GeneId> genes)
        {
            if (genes == null) throw new ArgumentNullException(nameof(genes));
            var found = new List<GeneComboId>();
            foreach (var combo in Combos)
            {
                if (combo.IsFormedBy(genes)) found.Add(combo.Id);
            }

            return found;
        }

        /// <summary>The combos <paramref name="gene"/> is part of, for the codex silhouettes.</summary>
        public static IReadOnlyList<GeneComboId> CombosWith(GeneId gene)
        {
            var found = new List<GeneComboId>();
            foreach (var combo in Combos)
            {
                if (combo.Genes.Has(gene)) found.Add(combo.Id);
            }

            return found;
        }
    }
}
