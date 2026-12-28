using System.Text;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.Modes;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// How the meta game reads on screen: icons, colours and the short lines
    /// for classes, gene kinds, buildings, modes and fates. One place, so the
    /// tree, the picker and the summary say things the same way.
    /// </summary>
    public static class Lexicon
    {
        public static IconId ClassIcon(HeroClassId heroClass)
        {
            switch (heroClass)
            {
                case HeroClassId.Duelist: return IconId.Duelist;
                case HeroClassId.Brute: return IconId.Brute;
                case HeroClassId.Alchemist: return IconId.Alchemist;
                case HeroClassId.Bard: return IconId.Bard;
                default: return IconId.Knight;
            }
        }

        public static Color ClassColor(HeroClassId heroClass) => HeroLooks.ClassColor(heroClass);

        public static Color KindColor(GeneKind kind)
        {
            switch (kind)
            {
                case GeneKind.Gift: return UiColors.Gift;
                case GeneKind.Burden: return UiColors.Burden;
                default: return UiColors.Quirk;
            }
        }

        public static IconId KindIcon(GeneKind kind)
        {
            switch (kind)
            {
                case GeneKind.Gift: return IconId.Gift;
                case GeneKind.Burden: return IconId.Burden;
                default: return IconId.Quirk;
            }
        }

        public static string KindName(GeneKind kind)
        {
            switch (kind)
            {
                case GeneKind.Gift: return "Gift";
                case GeneKind.Burden: return "Burden";
                default: return "Quirk";
            }
        }

        /// <summary>The kind explained in a few plain words.</summary>
        public static string KindHint(GeneKind kind)
        {
            switch (kind)
            {
                case GeneKind.Gift: return "pure upside";
                case GeneKind.Burden: return "harder, pays more gold";
                default: return "a trade";
            }
        }

        public static IconId BuildingIcon(BuildingId id)
        {
            switch (id)
            {
                case BuildingId.Barracks: return IconId.Barracks;
                case BuildingId.Forge: return IconId.Forge;
                case BuildingId.Infirmary: return IconId.Infirmary;
                case BuildingId.Apothecary: return IconId.Apothecary;
                case BuildingId.TrainingYard: return IconId.TrainingYard;
                case BuildingId.Nursery: return IconId.Nursery;
                case BuildingId.FamilyVault: return IconId.Vault;
                default: return IconId.MapRoom;
            }
        }

        public static IconId ModeIcon(GameModeId mode)
        {
            switch (mode)
            {
                case GameModeId.DailyDen: return IconId.Daily;
                case GameModeId.BossRush: return IconId.BossRush;
                case GameModeId.Gauntlet: return IconId.Gauntlet;
                case GameModeId.Classic: return IconId.Classic;
                case GameModeId.TrainingYard: return IconId.TrainingYard;
                default: return IconId.Bloodline;
            }
        }

        public static string Roman(int n)
        {
            if (n <= 0 || n > 3999) return n.ToString();
            int[] values = { 1000, 900, 500, 400, 100, 90, 50, 40, 10, 9, 5, 4, 1 };
            string[] glyphs = { "M", "CM", "D", "CD", "C", "XC", "L", "XL", "X", "IX", "V", "IV", "I" };
            var text = new StringBuilder();
            for (int i = 0; i < values.Length; i++)
            {
                while (n >= values[i])
                {
                    n -= values[i];
                    text.Append(glyphs[i]);
                }
            }

            return text.ToString();
        }

        /// <summary>A heir's fate as one short inscription for the tree.</summary>
        public static string FateLine(Heir heir, bool current)
        {
            switch (heir.Fate)
            {
                case HeirFate.Alive:
                    // The living family: someone never sent down may still die of old age, and a spouse never goes down.
                    if (heir.DeathYear.HasValue) return "Died of old age at " + heir.AgeIn(heir.DeathYear.Value);
                    if (!heir.IsBlood) return "Married in: stays home";
                    return current ? "Leads the family now" : "Waits to be chosen";
                case HeirFate.Fell:
                {
                    string killer = string.IsNullOrEmpty(heir.Killer) ? "the den" : heir.Killer;
                    string gold = heir.GoldCarried > 0 ? $", {heir.GoldLost} gold lost" : string.Empty;
                    string rest = heir.IsLaidToRest ? $". Laid to rest by {heir.LaidToRestBy}" : string.Empty;
                    return $"Fell to {killer} on floor {heir.FateFloor}{gold}{rest}";
                }
                case HeirFate.Escaped:
                    return heir.GoldBanked > 0
                        ? $"Escaped from floor {heir.FateFloor} with {heir.GoldBanked} gold"
                        : $"Escaped from floor {heir.FateFloor}";
                case HeirFate.Retired:
                    return "Retired to the manor";
                case HeirFate.StayedHome:
                    return "Stayed home";
                default:
                    return string.Empty;
            }
        }

        public static IconId FateIcon(Heir heir)
        {
            switch (heir.Fate)
            {
                case HeirFate.Fell: return heir.IsLaidToRest ? IconId.Candle : IconId.Skull;
                case HeirFate.Escaped: return IconId.Escape;
                case HeirFate.Retired:
                case HeirFate.StayedHome: return IconId.Manor;
                default: return IconId.Star;
            }
        }

        public static Color FateColor(Heir heir)
        {
            switch (heir.Fate)
            {
                case HeirFate.Fell: return heir.IsLaidToRest ? UiColors.Parchment : UiColors.Danger;
                case HeirFate.Escaped: return UiColors.Gold;
                default: return UiColors.Parchment;
            }
        }

        /// <summary>Why a building cannot be bought now, or null.</summary>
        public static string BuildReason(BuildCheck check, int? cost, Manor manor, BuildingId id)
        {
            switch (check)
            {
                case BuildCheck.Maxed: return "Fully built";
                case BuildCheck.NeedsGold: return cost.HasValue ? $"Needs {cost.Value} gold" : "Needs more gold";
                case BuildCheck.NeedsBoss:
                {
                    var boss = manor.RequiredBoss(id);
                    return boss.HasValue ? $"Beat {GaliosDen.Core.World.BossCatalog.Get(boss.Value).Name} once first" : "Beat the next boss first";
                }
                default: return null;
            }
        }

        /// <summary>Paints a portrait from an heir: class colour, family crest, skin and hair as their genes show them.</summary>
        public static void Paint(Portrait portrait, Heir heir)
        {
            var look = heir.Look;
            portrait.Set(ClassColor(heir.Class), HeroLooks.Crest(look), HeroLooks.SkinFor(look, heir.Genes), HeroLooks.HairFor(look, heir.Genes, HeroLooks.AgeOf(heir)), HeroLooks.EyesFor(look, heir.Genes),
                look.hairStyle, look.beard > 0, ClassIcon(heir.Class));
            portrait.Photograph(heir);
        }

        /// <summary>"Knight" or "Knight · Shield Wall" for cards.</summary>
        public static string ClassLine(Heir heir) => heir.ClassInfo.Name + "  \u00B7  " + heir.ClassInfo.AbilityName;

        public static string Signed(int percent) => percent > 0 ? "+" + percent + "%" : percent + "%";
    }
}
