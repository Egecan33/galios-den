using System;

namespace GaliosDen.Core.Model
{
    /// <summary>Decides the enemy's model and animation set in the presentation layer.</summary>
    public enum Archetype
    {
        Undead,
        Humanoid,
        Spirit,
        Caster,
        Rat,
        Spider,
        Bird,
        Brute,
        Cultist,
        Monk,
        Gatekeeper,
    }

    /// <summary>Decides the enemy's rules: reward, special behaviour.</summary>
    public enum EnemyKind
    {
        Common,
        GoldRat,
        Servant,
        Monk,
        Galio,
        Hexmother,
        Colossus,
        ShadeKnight,

        /// <summary>The final boss of floor 15: four phases, the four bosses' moves.</summary>
        FirstKeeper,

        /// <summary>The shade of an ancestor who fell on this floor.</summary>
        FallenKin,
    }

    /// <summary>Immutable catalogue entry: who the enemy is, not its rolled stats.</summary>
    public sealed class EnemyDefinition : IEquatable<EnemyDefinition>
    {
        public EnemyDefinition(string id, string name, Archetype archetype, EnemyKind kind, string variant = "", EnemyTraits traits = null)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Archetype = archetype;
            Kind = kind;
            Variant = variant ?? string.Empty;
            Traits = traits ?? EnemyTraits.None;
        }

        /// <summary>Stable key for saves, analytics and tests.</summary>
        public string Id { get; }

        public string Name { get; }

        public Archetype Archetype { get; }

        public EnemyKind Kind { get; }

        /// <summary>Optional look variant inside the archetype, e.g. "fire" for a caster.</summary>
        public string Variant { get; }

        /// <summary>How this character fights and what it says.</summary>
        public EnemyTraits Traits { get; }

        public bool Equals(EnemyDefinition other) => other != null && Id == other.Id;

        public override bool Equals(object obj) => Equals(obj as EnemyDefinition);

        public override int GetHashCode() => Id.GetHashCode();

        public override string ToString() => Name;
    }
}
