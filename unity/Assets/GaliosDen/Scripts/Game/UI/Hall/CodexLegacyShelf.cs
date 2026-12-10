using System.Collections.Generic;
using GaliosDen.Core.Locale;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Runs;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The Codex shelf of the family's legacy (unity/DESIGN.md, "The family's legacy"):
    /// a page for each boon and one for the spoils a felled boss leaves, each with a mark of its own.
    /// </summary>
    public static class CodexLegacyShelf
    {
        public const string Id = "legacy";

        public static string BoonKey(LegacyBoonId id) => "legacy:" + id;

        public const string SpoilsKey = "legacy:spoils";

        public static IconId BoonIcon(LegacyBoonId id)
        {
            switch (id)
            {
                case LegacyBoonId.Vigor: return IconId.Heart;
                case LegacyBoonId.Edge: return IconId.GearSword;
                case LegacyBoonId.ClearMind: return IconId.Star;
                case LegacyBoonId.Brew: return IconId.Flask;
                case LegacyBoonId.SecondWind: return IconId.SecondWind;
                default: return IconId.Legacy;
            }
        }

        private static CodexPicture Mark(IconId icon, Color ink) => CodexPicture.Medallion(icon, Color.Lerp(ink, Color.black, 0.72f), ink);

        internal static IEnumerable<CodexEntry> Entries(Progression family)
        {
            var legacy = LessonCatalog.For(DiscoveryLesson.Legacy);
            foreach (var info in LegacyCatalog.All)
            {
                int steps = family.Legacy.Steps(info.Id);
                var entry = new CodexEntry(BoonKey(info.Id), info.Name, true, Mark(BoonIcon(info.Id), UiColors.Gold))
                {
                    Kicker = steps > 0 ? Loc.Format("LEGACY BOON  ·  STEP {0} OF {1}", ("0", steps), ("1", info.MaxSteps)) : "LEGACY BOON",
                    Mastered = steps >= info.MaxSteps,
                };
                entry.Fact("Does", info.Summary);
                var next = family.Legacy.NextCost(info.Id);
                entry.Fact("Next", next.HasValue ? Loc.Format("Step {0} costs {1} legacy.", ("0", steps + 1), ("1", next.Value)) : "Every step is the family's.");
                entry.Fact("Earned", Loc.Format("{0} legacy earned, {1} left to spend.", ("0", family.LegacyEarned), ("1", family.LegacyPoints)));
                if (family.HasLearned(legacy)) entry.Link(CodexBook.LessonKey(legacy));
                yield return entry;
            }

            var spoilsLesson = LessonCatalog.For(DiscoveryLesson.BossSpoils);
            var spoils = new CodexEntry(SpoilsKey, "Boss Spoils", true, Mark(IconId.Spoils, UiColors.Danger))
            {
                Kicker = "IN EVERY DESCENT",
                Mastered = family.HasLearned(spoilsLesson),
            };
            spoils.Fact("Does", Loc.Format("Every boss felled adds {0} attack for the rest of the descent and heals half your health.", ("0", BossSpoils.Attack)));
            spoils.Fact("Pact", Loc.Format("A sworn pact takes a tenth of the spoils for each Blight, all of them from Blight {0}.", ("0", BossSpoils.BlightThatTakesAll)));
            if (family.HasLearned(spoilsLesson)) spoils.Link(CodexBook.LessonKey(spoilsLesson));
            yield return spoils;
        }
    }
}
