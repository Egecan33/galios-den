using System;
using System.Collections.Generic;
using GaliosDen.Core.Model;

namespace GaliosDen.Core.World
{
    /// <summary>
    /// The twenty enemies the Bloodline design adds: four per biome and four
    /// natives of the Deep, written as ready <see cref="EnemyDefinition"/>
    /// rows so the enemy catalog can take them as they are. The level data
    /// in <see cref="BiomeCatalog"/> already places them.
    /// <para>
    /// DESIGN's trait notation maps onto <see cref="EnemyTraits"/> like this:
    /// armor N is <c>WithArmor(100 - N)</c> (Good hits deal N% less, so armor
    /// 50 is the old ARMORED), evasion N is <c>WithDodge(N)</c>, erratic J is
    /// <c>WithWindup(1, J)</c>, windup S is <c>WithWindup(S)</c>, regen N is
    /// <c>WithRegen(N)</c>, life drain is <c>WithVampirism()</c>, HP and
    /// attack scales are <c>WithStats</c>.
    /// </para>
    /// </summary>
    public static class DenRoster
    {
        private static EnemyTraits T(string trait, string tell, string quote) => new EnemyTraits(trait, tell, quote);

        private static readonly EnemyDefinition[] Added =
        {
            // The Crypt
            Common("gravedigger", "Gravedigger", Archetype.Humanoid,
                T("DIGGER", "Heavy shovel, wide sweeps", "Dig two. Just in case.")),
            Common("coffin-mimic", "Coffin Mimic", Archetype.Brute,
                T("LIDDED", "GOOD hits glance off the lid", "Open me. I dare you.").WithArmor(70)),
            Common("candle-wraith", "Candle Wraith", Archetype.Spirit,
                T("FLICKERING", "Swings on a wobbly tempo", "Mind the drip.").WithWindup(1, 0.2)),
            Common("bone-hound", "Bone Hound", Archetype.Rat,
                T("HOUND", "Quick bites", "Fetch. Your bones.").WithWindup(0.8)),

            // The Hex Library
            Common("ink-imp", "Ink Imp", Archetype.Spirit,
                T("INKY", "Dodges some GOOD hits", "Splat! Missed me.").WithDodge(20)),
            Common("librarian-lich", "Librarian Lich", Archetype.Caster,
                T("STUDIOUS", "Heals before every swing", "Shh. This will be quiet.").WithRegen(4)),
            Common("living-tome", "Living Tome", Archetype.Caster,
                T("PAPER TEETH", "GOOD hits prick you back", "Read me. Ow? Ow.").WithThorns()),
            Common("crystal-golem", "Crystal Golem", Archetype.Brute,
                T("CRYSTAL", "GOOD hits do half damage", "Hit the glow. If you can.").WithArmor(50)),

            // The Ossuary Forge
            Common("forge-golem", "Forge Golem", Archetype.Brute,
                T("FURNACE", "Armored and tough", "Stoke. Smelt. Stomp.").WithArmor(60).WithStats(1.3)),
            Common("ember-bats", "Ember Bats", Archetype.Bird,
                T("SWARM", "Quick wings", "Screee! Times three.").WithWindup(0.85)),
            Common("chain-jailer", "Chain Jailer", Archetype.Humanoid,
                T("JAILER", "Grabs, then sweeps", "Your cell is ready.")),
            Common("slag-slime", "Slag Slime", Archetype.Spirit,
                T("MOLTEN", "Heals before every swing", "Blorp. Re-blorp.").WithRegen(6)),

            // The Shadow Court
            Common("masked-courtier", "Masked Courtier", Archetype.Humanoid,
                T("MASKED", "Dodges some GOOD hits", "Darling, you missed.").WithDodge(25)),
            Common("royal-executioner", "Royal Executioner", Archetype.Brute,
                T("HEADSMAN", "Hits very hard", "By royal order: hold still.").WithStats(1, 1.3)),
            Common("twin-shadows", "Twin Shadows", Archetype.Spirit,
                T("MIRRORED", "Swings on a wobbly tempo", "Which of us? Both.").WithWindup(1, 0.2)),
            Common("crossbow-guard", "Crossbow Guard", Archetype.Humanoid,
                T("SHIELDED", "GOOD hits glance off", "Halt. Then halt again.").WithArmor(75)),

            // Natives of the Deep
            Common("abyss-eye", "Abyss Eye", Archetype.Spirit,
                T("WATCHING", "Look for the weak spot", "I see you. All of you.")),
            Common("rust-sentinel", "Rust Sentinel", Archetype.Humanoid,
                T("RUSTED PLATE", "GOOD hits do half damage", "Still on duty. Forever.").WithArmor(50)),
            Common("den-leech", "Den Leech", Archetype.Rat,
                T("LEECH", "Drinks the HP it takes", "Mm. Family blood.").WithVampirism()),
            Common("mirror-shade", "Mirror Shade", Archetype.Spirit,
                T("REFLECTION", "Dodges some GOOD hits", "I am what you were.").WithDodge(30)),
        };

        /// <summary>The twenty new commons, biome by biome, Deep natives last.</summary>
        public static IReadOnlyList<EnemyDefinition> NewEnemies => Added;

        /// <summary>The definition for <paramref name="enemyId"/>, from the enemy catalog or the new roster; null when neither has it.</summary>
        public static EnemyDefinition Find(string enemyId)
        {
            if (enemyId == null) throw new ArgumentNullException(nameof(enemyId));
            foreach (var definition in EnemyCatalog.All())
            {
                if (definition.Id == enemyId) return definition;
            }

            foreach (var definition in Added)
            {
                if (definition.Id == enemyId) return definition;
            }

            return null;
        }

        private static EnemyDefinition Common(string id, string name, Archetype archetype, EnemyTraits traits) =>
            new EnemyDefinition(id, name, archetype, EnemyKind.Common, id, traits);
    }
}
