using System.Collections.Generic;

namespace GaliosDen.Core.Model
{
    /// <summary>
    /// The curated roster from the original console game, each character with
    /// a fighting style and a line of its own. Third-party characters and one
    /// slur were removed; One Punch Man became the One-Hit Monk. The four
    /// bosses rotate on every third floor.
    /// </summary>
    public static class EnemyCatalog
    {
        private static EnemyTraits T(string trait, string tell, string quote) => new EnemyTraits(trait, tell, quote);

        public static readonly EnemyDefinition Servant =
            new EnemyDefinition("servant", "Servant of Galio", Archetype.Cultist, EnemyKind.Servant, "",
                T("DEVOTED", "Feeds the next boss +75 HP", "For the gate! For the snacks!"));

        public static readonly EnemyDefinition Monk =
            new EnemyDefinition("monk", "One-Hit Monk", Archetype.Monk, EnemyKind.Monk, "",
                T("ONE PUNCH", "Only a PERFECT lands", "One punch. Make yours count.").WithDodge(100));

        public static readonly EnemyDefinition Galio =
            new EnemyDefinition("galio", "Gatekeeper Galio", Archetype.Gatekeeper, EnemyKind.Galio, "",
                T("GATEKEEPER", "Red ring = heavy slam", "None shall pass. Some shall pay.")
                    .WithWindup(1.15).WithHeavySlams(33));

        public static readonly EnemyDefinition Hexmother =
            new EnemyDefinition("hexmother", "The Hexmother", Archetype.Caster, EnemyKind.Hexmother, "hex",
                T("HEXER", "Fakes swings, then strikes fast", "Hee hee. Was that a swing? Was THIS?")
                    .WithFeints(45).WithStats(0.85));

        public static readonly EnemyDefinition Colossus =
            new EnemyDefinition("colossus", "Bone Colossus", Archetype.Undead, EnemyKind.Colossus, "colossus",
                T("COLOSSAL", "GOOD hits glance off. Go for PERFECT", "I am made of everyone who tried.")
                    .WithWindup(1.3).WithArmor(50).WithHeavySlams(20).WithStats(1.25, 1.1));

        public static readonly EnemyDefinition ShadeKnight =
            new EnemyDefinition("shade-knight", "The Shade Knight", Archetype.Humanoid, EnemyKind.ShadeKnight, "shade",
                T("SHADOW", "No ring, twin strikes. Trust the beat", "I am the knight you left behind.")
                    .WithHiddenRing(100).WithCombo().WithStats(1.0, 1.1));

        /// <summary>The bosses in floor order; see <see cref="Rules.Balance.BossFor"/>.</summary>
        public static IReadOnlyList<EnemyDefinition> Bosses { get; } = new[] { Galio, Hexmother, Colossus, ShadeKnight };

        private static readonly EnemyDefinition[] CommonRoster =
        {
            Common("skeletons", "Skeletons", Archetype.Undead, "bone",
                T("BONE SPIKES", "GOOD hits prick you back", "Mind the pointy bits.").WithThorns()),
            Common("baby-zombie", "Baby Zombie", Archetype.Undead, "baby",
                T("TINY", "Small and quick", "Mama said bite the knees.").WithWindup(0.8).WithStats(0.6)),
            Common("zombie", "Zombie", Archetype.Undead, "rot",
                T("SHAMBLING", "Slow, but hits hard", "Brains... eventually.").WithWindup(1.3).WithStats(1, 1.25)),
            Common("ghoul", "Ghoul", Archetype.Undead, "ghoul",
                T("MENDING", "Heals before every swing", "I mend between meals.").WithRegen(6)),
            Common("vampire", "Vampire", Archetype.Undead, "vampire",
                T("VAMPIRIC", "Drinks the HP it takes", "Just a sip. Then another.").WithVampirism()),
            Common("raging-warrior", "Raging Warrior", Archetype.Humanoid, "rage",
                T("BERSERK", "Red ring = heavy slam", "RAAAH! That is the whole plan.").WithHeavySlams(35)),
            Common("faceless-assassin", "Faceless Assassin", Archetype.Humanoid, "faceless",
                T("UNSEEN", "The ring may vanish", "You won't see this coming. Literally.").WithHiddenRing(50).WithWindup(0.9)),
            Common("slasher", "Slasher", Archetype.Humanoid, "slasher",
                T("FRENZY", "Strikes twice in a row", "One cut is never enough.").WithCombo().WithStats(1, 0.85)),
            Common("warden", "Warden", Archetype.Humanoid, "warden",
                T("ARMORED", "GOOD hits do half damage", "Nobody leaves my block.").WithArmor(50)),
            Common("con-man", "Con-man", Archetype.Humanoid, "conman",
                T("TRICKSTER", "Fakes some swings", "Trust me. Wait. No, don't.").WithFeints(35)),
            Common("wanderer", "Wanderer", Archetype.Humanoid, "wanderer",
                T("WEARY", "Slow and worn out", "Just passing through. Sadly, through you.").WithWindup(1.15).WithStats(0.85)),
            Common("yourself-but-better", "Yourself but Better", Archetype.Humanoid, "mirror",
                T("MIRROR", "Dodges some GOOD hits", "Everything you do, but on time.").WithDodge(25).WithStats(1, 1.1)),
            Common("wisp", "Wisp", Archetype.Spirit, "wisp",
                T("FLICKER", "The ring flickers out", "Blink and you'll miss me. Please blink.").WithHiddenRing(60).WithStats(0.7)),
            Common("phantom", "Phantom", Archetype.Spirit, "phantom",
                T("INTANGIBLE", "GOOD hits may pass through", "Boo. Also: ha, missed.").WithDodge(35)),
            Common("dancing-demons", "Dancing Demons", Archetype.Spirit, "demon",
                T("OFF-BEAT", "Swings on a wobbly tempo", "Dance with us! On our tempo.").WithWindup(1, 0.3)),
            Common("shock-wizard", "Shock Wizard", Archetype.Caster, "shock",
                T("STATIC", "Very fast swings", "Zap first, ask never.").WithWindup(0.75)),
            Common("earth-wizard", "Earth Wizard", Archetype.Caster, "earth",
                T("BEDROCK", "Slow, tough as stone", "I was here before the floor.").WithWindup(1.15).WithStats(1.4)),
            Common("fire-wizard", "Fire Wizard", Archetype.Caster, "fire",
                T("INFERNO", "Hits hard, burns out fast", "Everything burns if you believe.").WithStats(0.8, 1.35)),
            Common("windcaster-wizard", "Windcaster Wizard", Archetype.Caster, "wind",
                T("GUSTY", "Erratic, fakes swings", "Which way is the wind? Yes.").WithWindup(1, 0.2).WithFeints(20)),
            Common("craving-giant-rat", "Craving Giant Rat", Archetype.Rat, "giant",
                T("GNAWING", "Bites twice", "Is that cheese? Is that you?").WithCombo().WithStats(1.2)),
            Common("silver-rat", "Silver Rat", Archetype.Rat, "silver",
                T("SLIPPERY", "Quick, dodges some GOOD hits", "Silver tail, gone tail.").WithWindup(0.85).WithDodge(25)),
            new EnemyDefinition("gold-rat", "Gold Rat", Archetype.Rat, EnemyKind.GoldRat, "gold",
                T("GREEDY", "Triple gold, quick feet", "Finders keepers.").WithWindup(0.85)),
            Common("oversized-spider", "Oversized Spider", Archetype.Spider, "spider",
                T("AMBUSH", "Hides its ring, fakes swings", "Eight eyes, zero patience.").WithHiddenRing(35).WithFeints(15)),
            Common("ninja-flamingo", "Ninja Flamingo", Archetype.Bird, "flamingo",
                T("NINJA", "Lightning fast", "Pink is the color of stealth.").WithWindup(0.7).WithDodge(15)),
            Common("giant-penguin", "Giant Penguin", Archetype.Bird, "penguin",
                T("BELLY SLIDE", "Slow, heavy slides", "I came from the cold to be cold to you.").WithWindup(1.2).WithHeavySlams(30)),
            Common("hungry-cyclops", "Hungry Cyclops", Archetype.Brute, "cyclops",
                T("SMASH", "Big red slams", "Lunch has a sword today.").WithHeavySlams(40).WithStats(1.2, 1.2)),
            Common("grump", "Grump", Archetype.Brute, "grump",
                T("SULKING", "Slow, heals while sulking", "Go away. I'm busy being mad.").WithWindup(1.2).WithRegen(5)),
            Common("mutant", "Mutant", Archetype.Brute, "mutant",
                T("UNSTABLE", "Wobbly tempo, spiky hide", "Third arm says hello.").WithWindup(1, 0.25).WithThorns().WithHeavySlams(15)),
        };

        /// <summary>Enemies that can fill any non-boss slot, Gold Rat included.</summary>
        public static IReadOnlyList<EnemyDefinition> Commons => CommonRoster;

        public static IEnumerable<EnemyDefinition> All()
        {
            foreach (var definition in CommonRoster) yield return definition;
            yield return Servant;
            yield return Monk;
            foreach (var boss in Bosses) yield return boss;
        }

        public static EnemyDefinition BossDefinition(EnemyKind kind)
        {
            foreach (var boss in Bosses)
            {
                if (boss.Kind == kind) return boss;
            }

            throw new System.ArgumentOutOfRangeException(nameof(kind), kind, "Not a boss.");
        }

        private static EnemyDefinition Common(string id, string name, Archetype archetype, string variant, EnemyTraits traits) =>
            new EnemyDefinition(id, name, archetype, EnemyKind.Common, variant, traits);
    }
}
