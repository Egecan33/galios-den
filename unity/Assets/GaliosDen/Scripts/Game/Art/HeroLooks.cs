using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using UnityEngine;

namespace GaliosDen.Game.Art
{
    /// <summary>The six hair styles a <see cref="Look.hairStyle"/> index names.</summary>
    public enum HairStyle
    {
        Short,
        Long,
        Ponytail,
        Curly,
        Shaved,
        Braids,
    }

    /// <summary>The four beards a <see cref="Look.beard"/> index names; 0 is clean-shaven.</summary>
    public enum BeardStyle
    {
        None,
        Stubble,
        Full,
        Long,
    }

    /// <summary>
    /// The palettes an heir's <see cref="Look"/> indexes into, sized by the
    /// <see cref="Look"/> constants. The rules only breed numbers; this is
    /// where they become skin, hair and the family's colour. Crest colours are
    /// saturated and mid-to-light so a cape still reads against the dark den.
    /// </summary>
    public static class HeroLooks
    {
        /// <summary>Natural skin tones, light to deep. Golden rather than pink: the violet light of the den adds the rest.</summary>
        public static readonly Color[] SkinTones =
        {
            Palette.Hex(0xF6D2B2), // porcelain
            Palette.Hex(0xEDB487), // the original hero's skin, a little warmer
            Palette.Hex(0xE0A270),
            Palette.Hex(0xCF9058),
            Palette.Hex(0xBC7E4C),
            Palette.Hex(0xA0663C),
            Palette.Hex(0x84512F),
            Palette.Hex(0x6A4129), // deep
        };

        /// <summary>
        /// Black, dark brown, brown, auburn, ginger, blond, ash blond, flaxen. No family is born grey: an heir of
        /// twenty with stone-coloured hair read as an old one. Grey comes with the years (<see cref="Greying"/>) and
        /// with Old Soul.
        /// </summary>
        public static readonly Color[] HairColors =
        {
            Palette.Hex(0x2A2329), // black, lifted a touch so it does not vanish in the dark
            Palette.Hex(0x4B2F22),
            Palette.Hex(0x7A4E2E),
            Palette.Hex(0x8E3424),
            Palette.Hex(0xD9702A),
            Palette.Hex(0xEEC765),
            Palette.Hex(0xB4966A),
            Palette.Hex(0xF6E3B4),
        };

        /// <summary>Brown, hazel, green, blue, grey.</summary>
        public static readonly Color[] EyeColors =
        {
            Palette.Hex(0x5A3620),
            Palette.Hex(0x8F6A2A),
            Palette.Hex(0x3F9A5C),
            Palette.Hex(0x3D7BF2),
            Palette.Hex(0x7E8C9E),
        };

        /// <summary>The family colours: crimson, azure, emerald, amber, violet, teal, orange, rose.</summary>
        public static readonly Color[] CrestColors =
        {
            Palette.Hex(0xE2405A),
            Palette.Hex(0x3D7BF2),
            Palette.Hex(0x2FBF71),
            Palette.Hex(0xF2B632),
            Palette.Hex(0xA066F0),
            Palette.Hex(0x1FB8C4),
            Palette.Hex(0xF2762E),
            Palette.Hex(0xF06BA8),
        };

        public static readonly string[] CrestNames = { "crimson", "azure", "emerald", "amber", "violet", "teal", "orange", "rose" };

        /// <summary>
        /// The same family colours as cloth on the 3D heirs: deeper and dustier
        /// than the bright crests the UI glows with, so capes, sashes and aprons
        /// sit with the armour (mulberry, cobalt, moss, ochre, plum, deep teal,
        /// copper, dusky rose).
        /// </summary>
        public static readonly Color[] CrestCloth =
        {
            Palette.Hex(0x8C2A56),
            Palette.Hex(0x4055BD),
            Palette.Hex(0x3E8A5C),
            Palette.Hex(0xAF793F),
            Palette.Hex(0x7449A6),
            Palette.Hex(0x2E8E98),
            Palette.Hex(0xAA6546),
            Palette.Hex(0xB0587F),
        };

        /// <summary>Eagle Eye's irises: the one eye colour no family is born with.</summary>
        public static readonly Color GoldenEye = Palette.Hex(0xF2A51E);

        /// <summary>Old Soul's hair, before the bloodline's own colour shows through.</summary>
        public static readonly Color GreyHair = Palette.Hex(0xD4CCE0);

        /// <summary>
        /// The founder: a knight with the original hero's skin, brown hair and
        /// the crimson cape the game always had.
        /// </summary>
        public static Look Default => new Look(1, 2, (int)HairStyle.Short, (int)BeardStyle.None, 0, 0);

        public static Color Skin(Look look) => SkinTones[Index(look.skinTone, SkinTones.Length)];

        public static Color Hair(Look look) => HairColors[Index(look.hairColor, HairColors.Length)];

        public static Color Eyes(Look look) => EyeColors[Index(look.eyeColor, EyeColors.Length)];

        /// <summary>The house's crest colour from the wardrobe, over every heir's own (null: each heir's colour). Set by <see cref="HouseStyle"/>.</summary>
        public static Color? HouseCrest { get; internal set; }

        /// <summary>The house's cloak cloth from the wardrobe (null: each heir's colour). Set by <see cref="HouseStyle"/>.</summary>
        public static Color? HouseCloth { get; internal set; }

        public static Color Crest(Look look) => HouseCrest ?? CrestColors[Index(look.crestColor, CrestColors.Length)];

        /// <summary>The family colour as the heir's cloth: see <see cref="CrestCloth"/>. A cloak from the wardrobe wins, then a crest colour, deepened to cloth.</summary>
        public static Color CrestClothFor(Look look)
        {
            if (HouseCloth.HasValue) return HouseCloth.Value;
            if (HouseCrest.HasValue) return Color.Lerp(HouseCrest.Value, Palette.Night, 0.3f);
            return CrestCloth[Index(look.crestColor, CrestCloth.Length)];
        }

        public static HairStyle Style(Look look) => (HairStyle)Index(look.hairStyle, Look.HairStyles);

        public static BeardStyle Beard(Look look) => (BeardStyle)Index(look.beard, Look.Beards);

        /// <summary>
        /// The class's own cloth colour, for portraits and the family tree.
        /// Mid-dark, so the crest stays the brightest thing on the body.
        /// </summary>
        public static Color ClassColor(HeroClassId heroClass)
        {
            switch (heroClass)
            {
                case HeroClassId.Duelist: return Palette.Hex(0x2E3350);
                case HeroClassId.Brute: return Palette.Hex(0x7D5A43);
                case HeroClassId.Alchemist: return Palette.Hex(0x3B5F5A);
                case HeroClassId.Bard: return Palette.Hex(0x6E2B3A);
                default: return Palette.Hex(0x34508F);
            }
        }

        /// <summary>
        /// Genes that tint the skin, in the order they apply, and how far each
        /// pulls. Kept as data so a new gene is one row. Several tints stack:
        /// Glass Cannon and Hothead together end up a hot pink, which is fine.
        /// </summary>
        private static readonly GeneId[] SkinTintGenes =
        {
            GeneId.GlassCannon, GeneId.Squeamish, GeneId.GhostTouched, GeneId.Seasick, GeneId.ThinSkinned, GeneId.Hothead, GeneId.Stonehide, GeneId.CursedBlood,
        };

        private static readonly Color[] SkinTintColors =
        {
            Palette.Hex(0xEEF3FF), Palette.Hex(0xF4EFE0), Palette.Hex(0xBFD8FF), Palette.Hex(0x9CCB7A), Palette.Hex(0xFF9AA8), Palette.Hex(0xE5482F), Palette.Hex(0x9C9AA6), Palette.Hex(0xC8B8DC),
        };

        private static readonly float[] SkinTintAmounts = { 0.6f, 0.45f, 0.45f, 0.42f, 0.38f, 0.5f, 0.55f, 0.3f };

        /// <summary>Ember Blood's eyes: a lit coal.</summary>
        public static readonly Color EmberEye = Palette.Hex(0xFF7A1A);

        /// <summary>Cursed Blood's eyes: a sickly violet.</summary>
        public static readonly Color CursedEye = Palette.Hex(0xB15CFF);

        /// <summary>The skin an heir actually shows, after every tinting gene.</summary>
        public static Color SkinFor(Look look, IReadOnlyList<GeneId> genes)
        {
            var skin = Skin(look);
            for (int i = 0; i < SkinTintGenes.Length; i++)
            {
                if (Has(genes, SkinTintGenes[i])) skin = Color.Lerp(skin, SkinTintColors[i], SkinTintAmounts[i]);
            }

            return skin;
        }

        /// <summary>Old Soul turns the hair silver but keeps a trace of the family colour, so a parent's line still reads. Years do the same, slowly.</summary>
        public static Color HairFor(Look look, IReadOnlyList<GeneId> genes, int age = 0)
        {
            float grey = Has(genes, GeneId.OldSoul) ? 0.8f : Greying(age);
            return grey > 0f ? Color.Lerp(Hair(look), GreyHair, grey) : Hair(look);
        }

        /// <summary>The first grey shows after this age, and the hair is as grey as it gets at <see cref="GreyAge"/>.</summary>
        public const int FirstGreyAge = 42;
        public const int GreyAge = 68;

        /// <summary>From this age the face has lines.</summary>
        public const int LinedAge = 60;

        /// <summary>How grey <paramref name="age"/> has made the hair, 0 to 0.8.</summary>
        public static float Greying(int age) => 0.8f * Mathf.Clamp01((age - FirstGreyAge) / (float)(GreyAge - FirstGreyAge));

        /// <summary>The family's year, for the age an heir shows. Set by the flow; without it nobody ages.</summary>
        public static System.Func<int> Year { get; internal set; }

        /// <summary>An heir's years as their face shows them; those who died keep the age they died at.</summary>
        public static int AgeOf(Heir heir) => heir == null || Year == null ? 0 : Mathf.Max(0, heir.AgeIn(Year()));

        /// <summary>Eagle Eye gilds the eyes; Ember Blood and Cursed Blood light them from inside.</summary>
        public static Color EyesFor(Look look, IReadOnlyList<GeneId> genes)
        {
            if (Has(genes, GeneId.EagleEye)) return GoldenEye;
            if (Has(genes, GeneId.EmberBlood)) return EmberEye;
            if (Has(genes, GeneId.CursedBlood)) return CursedEye;
            return Eyes(look);
        }

        /// <summary>How brightly the irises glow (emission) for the genes that light them.</summary>
        public static float EyeGlowFor(IReadOnlyList<GeneId> genes)
        {
            if (Has(genes, GeneId.EagleEye)) return 0.35f;
            if (Has(genes, GeneId.EmberBlood)) return 1.4f;
            if (Has(genes, GeneId.CursedBlood)) return 0.8f;
            return 0f;
        }

        public static bool Has(IReadOnlyList<GeneId> genes, GeneId gene)
        {
            if (genes == null) return false;
            for (int i = 0; i < genes.Count; i++)
            {
                if (genes[i] == gene) return true;
            }

            return false;
        }

        private static int Index(int value, int count) => ((value % count) + count) % count;
    }
}
