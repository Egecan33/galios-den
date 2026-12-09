using System;
using System.Collections.Generic;

namespace GaliosDen.Core.Live
{
    /// <summary>The wardrobe's slots: one choice of each is worn at a time.</summary>
    public enum CosmeticKind
    {
        /// <summary>The colour of the house crest in the Hall and on the HUD.</summary>
        CrestColor,

        /// <summary>The device on the crest medallion.</summary>
        CrestShape,

        /// <summary>The heirs' cloak cloth and its trim.</summary>
        Cloak,

        /// <summary>The streak a slash leaves.</summary>
        Trail,

        /// <summary>An ornament in the Hall's camp.</summary>
        HallDecor,

        /// <summary>A word shown beside the house name on the boards.</summary>
        Title,
    }

    /// <summary>Where a cosmetic comes from.</summary>
    public enum CosmeticSource
    {
        /// <summary>Owned by every family from the start.</summary>
        Starter,

        /// <summary>Bought with Sigils in the wardrobe.</summary>
        Sigils,

        /// <summary>A House Rank reward.</summary>
        Rank,

        /// <summary>A season track reward; seasons come round again, so it is never gone for good.</summary>
        Season,

        /// <summary>A gift of the Hearth calendar.</summary>
        Hearth,
    }

    /// <summary>
    /// One cosmetic as data: what it is, what it costs and its look. Colours
    /// are 0xRRGGBB so the rules stay engine-free; the game turns them into
    /// colours. <see cref="Shape"/> is the crest device, the trail style or
    /// the Hall ornament, by index, for the game to draw.
    /// </summary>
    public sealed class CosmeticInfo
    {
        internal CosmeticInfo(string id, CosmeticKind kind, string name, string line, CosmeticSource source, int price, int color, int trim, int shape, int tier)
        {
            Id = id;
            Kind = kind;
            Name = name;
            Line = line;
            Source = source;
            Price = price;
            Color = color;
            Trim = trim;
            Shape = shape;
            Tier = tier;
        }

        /// <summary>Stable save key, e.g. "crest:ivory".</summary>
        public string Id { get; }

        public CosmeticKind Kind { get; }

        public string Name { get; }

        /// <summary>One short line for the wardrobe card.</summary>
        public string Line { get; }

        public CosmeticSource Source { get; }

        /// <summary>Sigils to buy it; 0 when it cannot be bought.</summary>
        public int Price { get; }

        /// <summary>Main colour, 0xRRGGBB; -1 when the item has none (titles).</summary>
        public int Color { get; }

        /// <summary>Second colour (a cloak's trim, a trail's core), 0xRRGGBB; -1 for none.</summary>
        public int Trim { get; }

        /// <summary>The crest device, trail style or Hall ornament, by index; 0 for none.</summary>
        public int Shape { get; }

        /// <summary>Titles only: 1 (plain) to 4 (gilded), how the board draws it.</summary>
        public int Tier { get; }

        public bool CanBuy => Source == CosmeticSource.Sigils && Price > 0;
    }

    /// <summary>
    /// Every cosmetic, as rows of data: a new one is one more row. Nothing
    /// here changes a fight. Sigils buy the <see cref="CosmeticSource.Sigils"/>
    /// rows; the others come from the rank, season and Hearth tracks.
    /// </summary>
    public static class CosmeticCatalog
    {
        // Crest devices the game knows how to draw.
        public const int ShapeBanner = 0;
        public const int ShapeShield = 1;
        public const int ShapeStar = 2;
        public const int ShapeCrown = 3;
        public const int ShapeCandle = 4;
        public const int ShapeHeart = 5;
        public const int ShapeSkull = 6;

        // Trail styles.
        public const int TrailPlain = 0;
        public const int TrailEmber = 1;
        public const int TrailFrost = 2;
        public const int TrailGilt = 3;
        public const int TrailShadow = 4;

        // Hall ornaments.
        public const int DecorNone = 0;
        public const int DecorLanterns = 1;
        public const int DecorTrophies = 2;
        public const int DecorStandards = 3;
        public const int DecorBrazier = 4;

        /// <summary>The colour that means "the heir's own family colour" for crests and cloaks.</summary>
        public const int FamilyColor = -2;

        private static readonly List<CosmeticInfo> Rows = new List<CosmeticInfo>();
        private static readonly Dictionary<string, CosmeticInfo> ById = new Dictionary<string, CosmeticInfo>();

        static CosmeticCatalog()
        {
            // Crest colours (8).
            Add("crest:family", CosmeticKind.CrestColor, "Blood Colour", "Each heir's own colour, as born.", CosmeticSource.Starter, 0, FamilyColor, -1, 0, 0);
            Add("crest:ivory", CosmeticKind.CrestColor, "Ivory", "Bone-white, for an old house.", CosmeticSource.Sigils, 40, 0xF1E9D2, -1, 0, 0);
            Add("crest:moss", CosmeticKind.CrestColor, "Moss", "The green of the den's mouth.", CosmeticSource.Sigils, 40, 0x6FA34A, -1, 0, 0);
            Add("crest:tide", CosmeticKind.CrestColor, "Tide", "Deep sea blue.", CosmeticSource.Sigils, 40, 0x2E86B8, -1, 0, 0);
            Add("crest:plum", CosmeticKind.CrestColor, "Plum", "A royal, bruised purple.", CosmeticSource.Sigils, 60, 0x8A3E8F, -1, 0, 0);
            Add("crest:ash", CosmeticKind.CrestColor, "Ash", "Grey of the cold hearth.", CosmeticSource.Rank, 0, 0x8C8A93, -1, 0, 0);
            Add("crest:goldleaf", CosmeticKind.CrestColor, "Gold Leaf", "Earned, not bought.", CosmeticSource.Rank, 0, 0xE8B23A, -1, 0, 0);
            Add("crest:ember", CosmeticKind.CrestColor, "Ember", "The Hearth's own glow.", CosmeticSource.Hearth, 0, 0xFF7A2E, -1, 0, 0);

            // Crest devices (7).
            Add("device:banner", CosmeticKind.CrestShape, "Banner", "The house banner.", CosmeticSource.Starter, 0, -1, -1, ShapeBanner, 0);
            Add("device:shield", CosmeticKind.CrestShape, "Shield", "A plain shield.", CosmeticSource.Sigils, 50, -1, -1, ShapeShield, 0);
            Add("device:star", CosmeticKind.CrestShape, "Star", "A star over the den.", CosmeticSource.Sigils, 70, -1, -1, ShapeStar, 0);
            Add("device:candle", CosmeticKind.CrestShape, "Candle", "For the ones who stayed below.", CosmeticSource.Sigils, 70, -1, -1, ShapeCandle, 0);
            Add("device:heart", CosmeticKind.CrestShape, "Heart", "A house that loves its own.", CosmeticSource.Hearth, 0, -1, -1, ShapeHeart, 0);
            Add("device:crown", CosmeticKind.CrestShape, "Crown", "House Rank 30.", CosmeticSource.Rank, 0, -1, -1, ShapeCrown, 0);
            Add("device:skull", CosmeticKind.CrestShape, "Skull", "A season's mark.", CosmeticSource.Season, 0, -1, -1, ShapeSkull, 0);

            // Cloak colourways (7): cloth, trim.
            Add("cloak:family", CosmeticKind.Cloak, "Family Cloth", "Each heir's own colour.", CosmeticSource.Starter, 0, FamilyColor, -1, 0, 0);
            Add("cloak:midnight", CosmeticKind.Cloak, "Midnight", "Navy cloth, silver trim.", CosmeticSource.Sigils, 60, 0x283A6E, 0xC9CED8, 0, 0);
            Add("cloak:forest", CosmeticKind.Cloak, "Forest", "Green cloth, bronze trim.", CosmeticSource.Sigils, 60, 0x2F6B3A, 0xB5803A, 0, 0);
            Add("cloak:wine", CosmeticKind.Cloak, "Wine", "Wine cloth, gold trim.", CosmeticSource.Sigils, 80, 0x7A1F33, 0xEDAF44, 0, 0);
            Add("cloak:snow", CosmeticKind.Cloak, "Snowfield", "White cloth, blue trim.", CosmeticSource.Rank, 0, 0xE8ECF2, 0x3D7BF2, 0, 0);
            Add("cloak:hearth", CosmeticKind.Cloak, "Hearthfire", "Orange cloth, soot trim.", CosmeticSource.Hearth, 0, 0xE0622A, 0x3A2A22, 0, 0);
            Add("cloak:night", CosmeticKind.Cloak, "Gabalio's Night", "Black cloth, ember trim.", CosmeticSource.Season, 0, 0x1E1A24, 0xFF5A3A, 0, 0);

            // Weapon trails (5).
            Add("trail:plain", CosmeticKind.Trail, "Plain Steel", "The blade's own gleam.", CosmeticSource.Starter, 0, 0xFFFFFF, 0xFFFFFF, TrailPlain, 0);
            Add("trail:ember", CosmeticKind.Trail, "Ember Edge", "Sparks follow the slash.", CosmeticSource.Sigils, 90, 0xFF7A2E, 0xFFE08A, TrailEmber, 0);
            Add("trail:frost", CosmeticKind.Trail, "Frost Edge", "A cold blue arc.", CosmeticSource.Sigils, 90, 0x7FD4FF, 0xFFFFFF, TrailFrost, 0);
            Add("trail:gilt", CosmeticKind.Trail, "Gilt Edge", "House Rank 20.", CosmeticSource.Rank, 0, 0xEDAF44, 0xFFF3C4, TrailGilt, 0);
            Add("trail:shadow", CosmeticKind.Trail, "Shade Edge", "A season's mark.", CosmeticSource.Season, 0, 0x8A5CF0, 0x22102E, TrailShadow, 0);

            // Hall ornaments (5).
            Add("decor:none", CosmeticKind.HallDecor, "Bare Camp", "Only the fire and the tent.", CosmeticSource.Starter, 0, -1, -1, DecorNone, 0);
            Add("decor:lanterns", CosmeticKind.HallDecor, "Lantern Row", "Lanterns along the path.", CosmeticSource.Sigils, 80, 0xFFC46A, -1, DecorLanterns, 0);
            Add("decor:trophies", CosmeticKind.HallDecor, "Trophy Rack", "Spoils of the den by the tent.", CosmeticSource.Rank, 0, 0xEDAF44, -1, DecorTrophies, 0);
            Add("decor:standards", CosmeticKind.HallDecor, "House Standards", "Two tall standards in the crest's colour.", CosmeticSource.Sigils, 120, -1, -1, DecorStandards, 0);
            Add("decor:brazier", CosmeticKind.HallDecor, "Great Brazier", "A season's fire.", CosmeticSource.Season, 0, 0xFF7A2E, -1, DecorBrazier, 0);

            // Titles in four tiers.
            Add("title:none", CosmeticKind.Title, "No Title", "Just the house name.", CosmeticSource.Starter, 0, -1, -1, 0, 0);
            Add("title:wanderer", CosmeticKind.Title, "the Wanderer", "Tier I. House Rank 5.", CosmeticSource.Rank, 0, -1, -1, 0, 1);
            Add("title:steadfast", CosmeticKind.Title, "the Steadfast", "Tier I. A week by the Hearth.", CosmeticSource.Hearth, 0, -1, -1, 0, 1);
            Add("title:dauntless", CosmeticKind.Title, "the Dauntless", "Tier II. House Rank 15.", CosmeticSource.Rank, 0, -1, -1, 0, 2);
            Add("title:bold", CosmeticKind.Title, "the Bold", "Tier II.", CosmeticSource.Sigils, 100, -1, -1, 0, 2);
            Add("title:delver", CosmeticKind.Title, "the Deep Delver", "Tier III. House Rank 35.", CosmeticSource.Rank, 0, -1, -1, 0, 3);
            Add("title:season", CosmeticKind.Title, "of the Season", "Tier III. A season's track.", CosmeticSource.Season, 0, -1, -1, 0, 3);
            Add("title:undying", CosmeticKind.Title, "the Undying", "Tier IV. House Rank 50.", CosmeticSource.Rank, 0, -1, -1, 0, 4);
        }

        public static IReadOnlyList<CosmeticInfo> All => Rows;

        public static CosmeticInfo Get(string id) => id != null && ById.TryGetValue(id, out var info) ? info : null;

        public static bool Exists(string id) => Get(id) != null;

        /// <summary>The starter row of a kind: what a new family wears.</summary>
        public static CosmeticInfo StarterOf(CosmeticKind kind)
        {
            foreach (var row in Rows)
            {
                if (row.Kind == kind && row.Source == CosmeticSource.Starter) return row;
            }

            throw new InvalidOperationException("No starter " + kind);
        }

        public static IEnumerable<CosmeticInfo> OfKind(CosmeticKind kind)
        {
            foreach (var row in Rows)
            {
                if (row.Kind == kind) yield return row;
            }
        }

        private static void Add(string id, CosmeticKind kind, string name, string line, CosmeticSource source, int price, int color, int trim, int shape, int tier)
        {
            var info = new CosmeticInfo(id, kind, name, line, source, price, color, trim, shape, tier);
            ById.Add(id, info);
            Rows.Add(info);
        }
    }

    /// <summary>The cosmetics a family owns and the one it wears in each slot.</summary>
    public sealed class Wardrobe
    {
        private readonly HashSet<string> _owned = new HashSet<string>();
        private readonly Dictionary<CosmeticKind, string> _worn = new Dictionary<CosmeticKind, string>();

        public Wardrobe()
        {
            foreach (var row in CosmeticCatalog.All)
            {
                if (row.Source == CosmeticSource.Starter) _owned.Add(row.Id);
            }
        }

        public IReadOnlyCollection<string> Owned => _owned;

        public bool Owns(string id) => _owned.Contains(id);

        /// <summary>Adds a cosmetic; false when unknown or already owned.</summary>
        public bool Add(string id) => CosmeticCatalog.Exists(id) && _owned.Add(id);

        /// <summary>What is worn in a slot (the starter when nothing was chosen).</summary>
        public CosmeticInfo Worn(CosmeticKind kind) =>
            _worn.TryGetValue(kind, out var id) ? CosmeticCatalog.Get(id) : CosmeticCatalog.StarterOf(kind);

        /// <summary>Wears an owned cosmetic in its slot.</summary>
        public bool Wear(string id)
        {
            var info = CosmeticCatalog.Get(id);
            if (info == null || !_owned.Contains(id)) return false;
            _worn[info.Kind] = id;
            return true;
        }

        /// <summary>The title text for the boards ("the Bold"), or empty.</summary>
        public string Title
        {
            get
            {
                var title = Worn(CosmeticKind.Title);
                return title.Tier > 0 ? title.Name : string.Empty;
            }
        }

        internal IEnumerable<KeyValuePair<CosmeticKind, string>> WornIds => _worn;
    }
}
