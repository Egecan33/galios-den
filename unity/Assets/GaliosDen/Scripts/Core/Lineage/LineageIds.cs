using System;

namespace GaliosDen.Core.Lineage
{
    /// <summary>The five hero classes; see unity/DESIGN.md.</summary>
    public enum HeroClassId
    {
        Knight,
        Duelist,
        Brute,
        Alchemist,
        Bard,
    }

    /// <summary>
    /// The genes an heir can carry, in the DESIGN order: gifts (1-15),
    /// burdens (16-30), quirks (31-50), then the later genes of any kind
    /// (51-60). The values are saved, so new genes go at the end.
    /// </summary>
    public enum GeneId
    {
        // Gifts
        EagleEye,
        IronGut,
        Lucky,
        Stonehide,
        SilverTongue,
        Haunted,
        Lightfoot,
        Bookworm,
        PerfectPitch,
        BeastFriend,
        EmberBlood,
        Prodigy,
        EchoBlade,
        SteadyHands,
        Stubborn,

        // Burdens
        ToneDeaf,
        NightBlind,
        Butterfingers,
        MirrorHanded,
        Colorblind,
        Nearsighted,
        Optimist,
        Squeamish,
        Clumsy,
        Daydreamer,
        Seasick,
        CursedBlood,
        ThinSkinned,
        ShakyHands,
        Restless,

        // Quirks
        Giant,
        Tiny,
        GlassCannon,
        OldSoul,
        Hothead,
        Sleepy,
        HeavyStep,
        Berserker,
        Glutton,
        Teetotaler,
        Hypochondriac,
        Magpie,
        Paranoid,
        GhostTouched,
        Collector,
        LateBloomer,
        EarlyRiser,
        Hoarder,
        Showboat,
        Gentle,

        // Later genes (51-60), in the order they were added: two gifts, two burdens, six quirks.
        ThickSkull,
        Grudge,
        Hiccups,
        StageFright,
        Sleepwalker,
        Pacifist,
        NightOwl,
        Fanged,
        Gambler,
        Loudmouth,

        // The rare senses (61-62): they change the whole picture for the whole descent.
        WordBlind,
        TopsyTurvy,
    }

    /// <summary>The named gene combos; see unity/DESIGN.md.</summary>
    public enum GeneComboId
    {
        Mountain,
        Sparrow,
        Virtuoso,
        SecondSight,
        LostInFog,
        Wildfire,
        Elder,
        LastStand,
        Medium,
        TreasureNose,
        Charmer,
        Scribe,

        // Later combos.
        Dreamwalker,
        BloodFeud,
        HighRoller,
        Saint,
    }

    /// <summary>
    /// How an heir looks, as indexes into palettes the game owns. The rules
    /// only breed these numbers; Unity turns them into skin, hair and cloth.
    /// </summary>
    [Serializable]
    public struct Look
    {
        /// <summary>Palette sizes the game provides. Indexes are always in range.</summary>
        public const int SkinTones = 8;
        public const int HairColors = 8;
        public const int HairStyles = 6;
        public const int Beards = 4;
        public const int EyeColors = 5;
        public const int CrestColors = 8;

        public int skinTone;
        public int hairColor;
        public int hairStyle;

        /// <summary>0 is clean-shaven.</summary>
        public int beard;

        public int eyeColor;

        /// <summary>The family's colour: tabard, banner and tree. Fixed for the whole bloodline.</summary>
        public int crestColor;

        public Look(int skinTone, int hairColor, int hairStyle, int beard, int eyeColor, int crestColor)
        {
            this.skinTone = Wrap(skinTone, SkinTones);
            this.hairColor = Wrap(hairColor, HairColors);
            this.hairStyle = Wrap(hairStyle, HairStyles);
            this.beard = Wrap(beard, Beards);
            this.eyeColor = Wrap(eyeColor, EyeColors);
            this.crestColor = Wrap(crestColor, CrestColors);
        }

        private static int Wrap(int value, int count) => ((value % count) + count) % count;
    }
}
