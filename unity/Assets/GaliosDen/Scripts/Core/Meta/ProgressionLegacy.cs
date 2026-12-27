using GaliosDen.Core.Model;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Runs;

namespace GaliosDen.Core.Meta
{
    /// <summary>The family's legacy on the progression: points earned by deeds, boons bought with them.</summary>
    public sealed partial class Progression
    {
        public LegacyBook Legacy => _state.Legacy;

        /// <summary>Points the family's deeds have earned in all.</summary>
        public int LegacyEarned => LegacyCatalog.Earned(Stats, Feats);

        /// <summary>Points left to spend.</summary>
        public int LegacyPoints => System.Math.Max(0, LegacyEarned - Legacy.Spent);

        public LegacyCheck CheckLegacy(LegacyBoonId id) => Legacy.Check(id, LegacyPoints);

        /// <summary>Buys the next step of a boon; false when it is maxed or the points fall short.</summary>
        public bool TryLegacy(LegacyBoonId id)
        {
            if (CheckLegacy(id) != LegacyCheck.Ok) return false;
            Legacy.Buy(id);
            Changed?.Invoke();
            return true;
        }
    }

    internal static class LegacyProfiles
    {
        /// <summary>Adds the legacy's boons to a built heir in the modes where the Manor counts.</summary>
        internal static HeroProfile WithLegacy(this HeroProfile profile, LegacyBook legacy, GameModeId mode)
        {
            if (legacy != null && ModeCatalog.RulesFor(mode).ManorApplies) legacy.Apply(profile);
            return profile;
        }

        /// <summary>The boons a saved descent's hero went down with (<see cref="ProfileSourceRecord.legacy"/>).</summary>
        internal static HeroProfile WithLegacy(this HeroProfile profile, ProfileSourceRecord source, GameModeId mode)
        {
            if (!source.hasLegacy) return profile;
            var book = new LegacyBook();
            book.Load(source.legacy);
            return profile.WithLegacy(book, mode);
        }

        /// <summary>Writes the family's boons into a hero's record, so what is bought later does not reach the den.</summary>
        internal static ProfileSourceRecord KeepLegacy(this ProfileSourceRecord source, LegacyBook legacy)
        {
            source.legacy = legacy.Save();
            source.hasLegacy = true;
            return source;
        }
    }
}
