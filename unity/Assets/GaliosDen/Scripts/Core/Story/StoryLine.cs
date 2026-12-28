using System;
using System.Collections.Generic;
using GaliosDen.Core.Locale;
using GaliosDen.Core.World;

namespace GaliosDen.Core.Story
{
    /// <summary>Who speaks on the speech plate: the five wardens, Gabalio with red eyes, and a shade of the player's own family.</summary>
    public enum StorySpeaker
    {
        Galio,
        Hexmother,
        Colossus,
        ShadeKnight,
        FirstKeeper,
        UltimateGalio,

        /// <summary>A Fallen Kin: one of the family, met below.</summary>
        Shade,
    }

    /// <summary>When a line is said.</summary>
    public enum StoryMoment
    {
        /// <summary>The walk-in, before the first challenge.</summary>
        Meet,

        /// <summary>The fight turns: the boss enters a phase.</summary>
        Phase,

        /// <summary>The boss has beaten the hero.</summary>
        Victory,

        /// <summary>The hero has beaten the boss.</summary>
        Defeat,
    }

    /// <summary>
    /// How much a line has to do with this very meeting. The picker takes the
    /// highest tier that has something to say, so what a warden remembers comes
    /// before what a warden always says.
    /// </summary>
    public enum StoryTier
    {
        /// <summary>What they say to anyone at this point of the relation.</summary>
        Pool,

        /// <summary>Something they notice: an heirloom of theirs, a gene, a lost fight.</summary>
        Notice,

        /// <summary>Someone of the family who fell to them.</summary>
        Memory,

        /// <summary>Said once in the life of a house, the moment it becomes true.</summary>
        Once,
    }

    /// <summary>
    /// One line somebody in the den says. The id is stable: a recording is
    /// named after it and the save remembers it. A line with a name or a number
    /// in it stays text (<see cref="Voiced"/> is false).
    /// </summary>
    public sealed class StoryLine
    {
        private readonly Func<StoryFacts, bool> _when;

        internal StoryLine(string id, StorySpeaker speaker, StoryMoment moment, StoryTier tier, int rest, string text, Func<StoryFacts, bool> when)
        {
            Id = id;
            Speaker = speaker;
            Moment = moment;
            Tier = tier;
            Rest = rest;
            Text = text;
            _when = when;
        }

        public string Id { get; }

        public StorySpeaker Speaker { get; }

        public StoryMoment Moment { get; }

        public StoryTier Tier { get; }

        /// <summary>How many other lines this speaker says at this moment before the line may come again.</summary>
        public int Rest { get; }

        /// <summary>The English text; <c>{kin}</c> and the like are filled from the facts (<see cref="Words"/>).</summary>
        public string Text { get; }

        /// <summary>No name and no number in it, so one recording fits every family.</summary>
        public bool Voiced => Text.IndexOf('{') < 0;

        /// <summary>True when the line is true in this meeting.</summary>
        public bool Fits(StoryFacts facts) => _when == null || _when(facts);

        /// <summary>The line as it is shown: the text, with this family's names and numbers in it.</summary>
        public string Words(StoryFacts facts)
        {
            if (Voiced) return Text;
            return Loc.Format(Text,
                ("heir", facts.HeirName), ("kin", facts.KinName), ("house", facts.HouseName),
                ("years", facts.YearsSince), ("met", facts.HouseMet), ("down", facts.HouseDown));
        }

        public override string ToString() => Id;
    }

    /// <summary>Who a speaker is.</summary>
    public static class StorySpeakers
    {
        public static StorySpeaker Of(BossId boss)
        {
            switch (boss)
            {
                case BossId.Galio: return StorySpeaker.Galio;
                case BossId.Hexmother: return StorySpeaker.Hexmother;
                case BossId.Colossus: return StorySpeaker.Colossus;
                case BossId.ShadeKnight: return StorySpeaker.ShadeKnight;
                case BossId.FirstKeeper: return StorySpeaker.FirstKeeper;
                case BossId.UltimateGalio: return StorySpeaker.UltimateGalio;
                default: throw new ArgumentOutOfRangeException(nameof(boss), boss, null);
            }
        }

        /// <summary>The boss behind a speaker; null for a shade.</summary>
        public static BossId? BossOf(StorySpeaker speaker)
        {
            switch (speaker)
            {
                case StorySpeaker.Galio: return BossId.Galio;
                case StorySpeaker.Hexmother: return BossId.Hexmother;
                case StorySpeaker.Colossus: return BossId.Colossus;
                case StorySpeaker.ShadeKnight: return BossId.ShadeKnight;
                case StorySpeaker.FirstKeeper: return BossId.FirstKeeper;
                case StorySpeaker.UltimateGalio: return BossId.UltimateGalio;
                default: return null;
            }
        }

        public static IReadOnlyList<StorySpeaker> All { get; } = (StorySpeaker[])Enum.GetValues(typeof(StorySpeaker));
    }
}
