using GaliosDen.Core.Meta;
using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// How the Pact of Damnation looks: an icon and a colour for every
    /// condition (by the boss that unlocks it), the Blight sigil's colour as
    /// Blight rises, and the words the HUD and summary share.
    /// </summary>
    public static class PactArt
    {
        /// <summary>The Blight sigil's ink: a sick green-gold.</summary>
        public static readonly Color Blight = Palette.Hex(0xB6D45A);

        /// <summary>Deep Blight (20 and up) turns the sigil red.</summary>
        public static readonly Color DeepBlight = Palette.Hex(0xE5484D);

        public static readonly Color Face = Palette.Hex(0x1E2414);

        public static Color BlightColor(int blight) =>
            blight <= 0 ? TypeKit.Faint : Color.Lerp(Blight, DeepBlight, Mathf.Clamp01((blight - 8) / 20f));

        public static IconId Icon(PactConditionId id)
        {
            switch (id)
            {
                case PactConditionId.WhettedFangs: return IconId.Fang;
                case PactConditionId.BloatedFlesh: return IconId.Heart;
                case PactConditionId.BitterDraughts: return IconId.Flask;
                case PactConditionId.WitheredHeir: return IconId.Burden;
                case PactConditionId.GateToll: return IconId.Coin;
                case PactConditionId.QuickenedPulse: return IconId.Gauntlet;
                case PactConditionId.NarrowPath: return IconId.TrainingYard;
                case PactConditionId.ForkedTongues: return IconId.Combo;
                case PactConditionId.VeiledDen: return IconId.Eye;
                case PactConditionId.RustAndRot: return IconId.Forge;
                case PactConditionId.StoneSkin: return IconId.Knight;
                case PactConditionId.GildedHost: return IconId.Crown;
                case PactConditionId.BloodFury: return IconId.Skull;
                case PactConditionId.SleepingRelics: return IconId.Heirloom;
                case PactConditionId.EndlessLitany: return IconId.Book;
                case PactConditionId.WardensWrath: return IconId.BossRush;
                case PactConditionId.SealedGate: return IconId.Lock;
                case PactConditionId.TaintedBlood: return IconId.Quirk;
                case PactConditionId.Hourglass: return IconId.Hourglass;
                case PactConditionId.ColdHearth: return IconId.Candle;
                default: return IconId.Blight;
            }
        }

        /// <summary>Each boss's conditions share a tint, so the sheet reads as five chapters.</summary>
        public static Color Ink(PactConditionId id) => BossInk(PactCatalog.Get(id).UnlockedBy);

        public static Color BossInk(BossId boss)
        {
            switch (boss)
            {
                case BossId.Galio: return Palette.Hex(0xE8A15A);
                case BossId.Hexmother: return Palette.Hex(0xB58BFF);
                case BossId.Colossus: return Palette.Hex(0xD9CBA8);
                case BossId.ShadeKnight: return Palette.Hex(0x6FC7E8);
                default: return Palette.Hex(0xE5484D);
            }
        }

        public static string BossName(BossId boss) => boss == BossId.Galio ? "Gabalio" : BossCatalog.Get(boss).Name;

        /// <summary>"Blight 12": the number the sigil carries.</summary>
        public static string BlightLabel(int blight) => "BLIGHT " + blight;

        /// <summary>The sworn conditions as one line each ("Whetted Fangs II: Enemies hit 12% harder").</summary>
        public static string SwornLines(Pact pact)
        {
            if (pact == null || pact.IsEmpty) return "No pact sworn.";
            var text = new System.Text.StringBuilder();
            foreach (var condition in PactCatalog.All)
            {
                int rank = pact.Rank(condition.Id);
                if (rank <= 0) continue;
                if (text.Length > 0) text.Append('\n');
                text.Append("<b>").Append(condition.Name);
                if (condition.MaxRank > 1) text.Append(' ').Append(Lexicon.Roman(rank));
                text.Append(".</b> ").Append(condition.RuleAt(rank));
            }

            return text.ToString();
        }
    }
}
