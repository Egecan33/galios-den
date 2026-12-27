using System.Collections.Generic;
using System.Globalization;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Locale;
using GaliosDen.Game.Characters;
using UnityEngine;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The words, colours and icons every gear screen shares, so an item reads
    /// the same on a card, in the satchel, in a reveal and in the Codex. Every
    /// number comes from the core; nothing here is a rule.
    /// </summary>
    public static class GearUi
    {
        private static readonly string[] SlotNames = { "Weapon", "Armor", "Charm", "Helm", "Boots", "Ring" };
        private static readonly IconId[] SlotIcons = { IconId.GearSword, IconId.GearArmor, IconId.GearCharm, IconId.GearHelm, IconId.GearBoots, IconId.GearRing };

        /// <summary>The rarity's colour: the same one the trim of the worn model glows in.</summary>
        public static Color RarityColor(GearRarity rarity) => GearLook.ColorOf(rarity);

        public static string RarityName(GearRarity rarity) => GearRarities.NameOf(rarity);

        public static string SlotName(GearSlot slot) => SlotNames[Mathf.Clamp((int)slot, 0, SlotNames.Length - 1)];

        /// <summary>The silhouette of an empty slot.</summary>
        public static IconId SlotIcon(GearSlot slot) => SlotIcons[Mathf.Clamp((int)slot, 0, SlotIcons.Length - 1)];

        public static IconId IconOf(GearItem item) => IconOf(item.Base);

        /// <summary>The silhouette of a base, from the model its item is drawn with.</summary>
        public static IconId IconOf(GearBaseInfo info)
        {
            switch (info.ModelKey)
            {
                case "sword": return IconId.GearSword;
                case "axe": return IconId.GearAxe;
                case "spear": return IconId.GearSpear;
                case "dagger": return IconId.GearDagger;
                case "hammer": return IconId.GearHammer;
                case "whip": return IconId.GearWhip;
                case "robe": return IconId.GearRobe;
                case "coin": return IconId.Coin;
                case "vial": return IconId.Flask;
                case "herb": return IconId.Nursery;
                case "flame": return IconId.Candle;
                case "hood": return IconId.GearHood;
                case "crown": return IconId.Crown;
                default: return SlotIcon(info.Slot);
            }
        }

        /// <summary>"RARE", "RARE +2" once the item has levels, "SHINY RARE" for a shiny.</summary>
        public static string Kicker(GearItem item)
        {
            string rarity = Rarity(item).ToUpperInvariant();
            // Joined, so the rarity is translated as the phrase it is and the level stays a number.
            return item.Level > 0 ? Loc.Join("  ", new[] { rarity, "+" + item.Level }) : rarity;
        }

        /// <summary>The pale gold of every shiny mark.</summary>
        public static Color ShinyColour => ShinyGleam.Colour;

        /// <summary>"Rare" or "Shiny Rare": the rarity as the item's name says it.</summary>
        public static string Rarity(GearItem item) => (item.IsShiny ? "Shiny " : string.Empty) + RarityName(item.Rarity);

        /// <summary>"Rare helm, level 2 of 5" ("Shiny Rare helm" for a shiny).</summary>
        public static string Describe(GearItem item) =>
            Rarity(item) + " " + SlotName(item.Slot).ToLowerInvariant() + ", level " + item.Level + " of " + GearTuning.MaxLevel;

        /// <summary>The item's power as a whole number.</summary>
        public static int Power(GearItem item) => Mathf.RoundToInt((float)item.Power);

        public static string Tinted(string text, Color color) => "<color=#" + ColorUtility.ToHtmlStringRGB(color) + ">" + text + "</color>";

        /// <summary>The item's name in its rarity's colour (rich text); a shiny's starts "Shiny" in the gleam's gold.</summary>
        public static string Named(GearItem item) =>
            (item.IsShiny ? Tinted("Shiny ", ShinyGleam.Colour) : string.Empty) + Tinted(item.Name, Color.Lerp(RarityColor(item.Rarity), Color.white, 0.25f));

        /// <summary>A chance from 0 to 1 as plain percent: "50%", "0.4%".</summary>
        public static string Chance(double share)
        {
            double percent = share * 100.0;
            string format = percent >= 10 || percent == System.Math.Floor(percent) ? "0" : percent >= 1 ? "0.#" : "0.##";
            return percent.ToString(format, CultureInfo.InvariantCulture) + "%";
        }

        /// <summary>The durability bar's colour: green while sound, gold when worn, red near breaking.</summary>
        public static Color DurabilityColor(double share) =>
            share <= 0 ? UiColors.Danger : share < 0.25 ? Color.Lerp(UiColors.Danger, UiColors.Gold, 0.35f) : share < 0.6 ? UiColors.Gold : UiColors.Heal;

        /// <summary>"Rusted Barbute, Gilded Tooth and 2 more", in rarity colours.</summary>
        public static string List(IReadOnlyList<GearItem> items, int most = 2)
        {
            if (items == null || items.Count == 0) return "nothing";
            var names = new List<string>();
            int shown = Mathf.Min(most, items.Count);
            for (int i = 0; i < shown; i++) names.Add(Named(items[i]));
            if (items.Count > shown) names.Add(items.Count - shown + " more");
            return Loc.List(names);
        }

        /// <summary>
        /// What a body holds, in a line: its best item (the one a shade is sure to give back) by name, and how many more.
        /// Untinted for a line that sits among other coloured parts, so the sink still sees it whole.
        /// </summary>
        public static string BestAndMore(IReadOnlyList<GearItem> items, bool tinted = true)
        {
            if (items == null || items.Count == 0) return "nothing";
            var best = GearBodyRules.Best(items);
            string name = tinted ? Named(best) : (best.IsShiny ? "Shiny " : string.Empty) + best.Name;
            return items.Count == 1 ? name : Loc.List(new[] { name, items.Count - 1 + " more" });
        }

        /// <summary>"3 items" or "1 item".</summary>
        public static string Count(int items) => items == 1 ? "1 item" : items + " items";

        /// <summary>"Deniz's body on floor 6".</summary>
        public static string BodyPlace(Heir heir, int floor) => (heir != null ? heir.Name : "the fallen heir") + "'s body on floor " + floor;

        /// <summary>The items of a list, strongest and rarest first, as a new list.</summary>
        public static List<GearItem> Sorted(IEnumerable<GearItem> items, bool byPower)
        {
            var list = new List<GearItem>(items);
            list.Sort((a, b) =>
            {
                int first = byPower ? b.Power.CompareTo(a.Power) : ((int)b.Rarity).CompareTo((int)a.Rarity);
                if (first != 0) return first;
                int second = byPower ? ((int)b.Rarity).CompareTo((int)a.Rarity) : b.Power.CompareTo(a.Power);
                if (second != 0) return second;
                int slot = ((int)a.Slot).CompareTo((int)b.Slot);
                return slot != 0 ? slot : string.CompareOrdinal(a.Key, b.Key);
            });
            return list;
        }
    }
}
