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

    /// <summary>The fifteen genes an heir can carry; see unity/DESIGN.md.</summary>
    public enum GeneId
    {
        EagleEye,
        IronGut,
        Lucky,
        Stonehide,
        Giant,
        Tiny,
        GlassCannon,
        OldSoul,
        Hothead,
        ToneDeaf,
        NightBlind,
        Butterfingers,
        MirrorHanded,
        SilverTongue,
        Haunted,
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
