using System;
using GaliosDen.Core.Live;
using GaliosDen.Game.UI;
using UnityEngine;

namespace GaliosDen.Game.Art
{
    /// <summary>
    /// What the family wears, as the game draws it: the crest colour and
    /// device on the Hall header, the banners and the HUD; the cloak on the
    /// 3D heir; the colour of the blade's trail; the Hall's ornament. The
    /// wardrobe sets it, and a preview lays one item over it while the
    /// player looks (nothing is bought or worn by a preview).
    /// </summary>
    public static class HouseStyle
    {
        private static Wardrobe _wardrobe;
        private static CosmeticInfo _preview;
        private static CosmeticInfo _crest, _device, _cloak, _trail, _decor;

        /// <summary>Something drawn changed: the director recolours the Hall and rebuilds the heir.</summary>
        public static event Action Changed;

        /// <summary>The item being previewed, or null.</summary>
        public static CosmeticInfo Previewing => _preview;

        /// <summary>Follows a family's wardrobe.</summary>
        public static void Use(Wardrobe wardrobe)
        {
            _wardrobe = wardrobe;
            _preview = null;
            Apply();
        }

        /// <summary>Shows one item over what is worn, until <see cref="EndPreview"/>.</summary>
        public static void Preview(CosmeticInfo item)
        {
            _preview = item;
            Apply();
        }

        public static void EndPreview()
        {
            if (_preview == null) return;
            _preview = null;
            Apply();
        }

        /// <summary>Reads the wardrobe again (after wearing or buying).</summary>
        public static void Apply()
        {
            var crest = Slot(CosmeticKind.CrestColor);
            var device = Slot(CosmeticKind.CrestShape);
            var cloak = Slot(CosmeticKind.Cloak);
            var trail = Slot(CosmeticKind.Trail);
            var decor = Slot(CosmeticKind.HallDecor);
            bool changed = crest != _crest || device != _device || cloak != _cloak || trail != _trail || decor != _decor;
            _crest = crest;
            _device = device;
            _cloak = cloak;
            _trail = trail;
            _decor = decor;
            HeroLooks.HouseCrest = ColorOf(crest);
            HeroLooks.HouseCloth = ColorOf(cloak);
            if (changed) Changed?.Invoke();
        }

        private static CosmeticInfo Slot(CosmeticKind kind)
        {
            if (_preview != null && _preview.Kind == kind) return _preview;
            return _wardrobe != null ? _wardrobe.Worn(kind) : CosmeticCatalog.StarterOf(kind);
        }

        /// <summary>The crest's device as an icon.</summary>
        public static IconId Device => DeviceIcon(_device);

        /// <summary>The cloak's trim colour, or null for the family cloth.</summary>
        public static Color? CloakTrim => _cloak != null && _cloak.Trim >= 0 ? Hex(_cloak.Trim) : (Color?)null;

        /// <summary>The colour of the blade's trail, or null for plain steel (no trail drawn).</summary>
        public static Color? TrailColor => _trail != null && _trail.Shape != CosmeticCatalog.TrailPlain ? Hex(_trail.Color) : (Color?)null;

        /// <summary>The Hall's ornament (see <see cref="CosmeticCatalog.DecorNone"/>).</summary>
        public static int Decor => _decor != null ? _decor.Shape : CosmeticCatalog.DecorNone;

        /// <summary>An item's colour, or null when it means "the family's own".</summary>
        public static Color? ColorOf(CosmeticInfo item) =>
            item == null || item.Color == CosmeticCatalog.FamilyColor || item.Color < 0 ? (Color?)null : Hex(item.Color);

        public static IconId DeviceIcon(CosmeticInfo device)
        {
            switch (device != null ? device.Shape : CosmeticCatalog.ShapeBanner)
            {
                case CosmeticCatalog.ShapeShield: return IconId.Shield;
                case CosmeticCatalog.ShapeStar: return IconId.Star;
                case CosmeticCatalog.ShapeCrown: return IconId.Crown;
                case CosmeticCatalog.ShapeCandle: return IconId.Candle;
                case CosmeticCatalog.ShapeHeart: return IconId.Heart;
                case CosmeticCatalog.ShapeSkull: return IconId.Skull;
                default: return IconId.Bloodline;
            }
        }

        /// <summary>The icon a wardrobe row shows for an item.</summary>
        public static IconId IconOf(CosmeticInfo item)
        {
            switch (item.Kind)
            {
                case CosmeticKind.CrestColor: return IconId.Bloodline;
                case CosmeticKind.CrestShape: return DeviceIcon(item);
                case CosmeticKind.Cloak: return IconId.Cloak;
                case CosmeticKind.Trail: return IconId.Trail;
                case CosmeticKind.HallDecor: return item.Shape == CosmeticCatalog.DecorBrazier ? IconId.Flame : item.Shape == CosmeticCatalog.DecorTrophies ? IconId.Feats : item.Shape == CosmeticCatalog.DecorLanterns ? IconId.Candle : IconId.Manor;
                default: return IconId.Laurel;
            }
        }

        /// <summary>A colour to show an item by in the wardrobe (its own, or the family's for the starters).</summary>
        public static Color Swatch(CosmeticInfo item, Color family) => ColorOf(item) ?? family;

        public static Color Hex(int rgb) => new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
    }
}
