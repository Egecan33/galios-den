using System;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using UnityEngine;
using UnityEngine.UI;
using static GaliosDen.Game.UI.Sdf;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The drawings of the den events, the later genes, their combos and the
    /// later elite traits: white shapes on their own small atlas, drawn the
    /// way the icons are and tinted where they are used. The atlas is baked
    /// the first time a drawing is asked for.
    /// </summary>
    public static class DenArt
    {
        private const int AtlasWidth = 1024;
        private const int AtlasHeight = 512;
        private const int Cell = 112;
        private const int Pad = 3;

        private enum Glyph
        {
            ShutGate,
            CarvedHall,
            OpenLedger,
            LingeringShade,
            RankDeeper,
            BuckledPack,
            QuenchingTrough,
            HoodedTrader,
            WhisperingIdol,
            TitheBowl,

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
            WordBlind,
            TopsyTurvy,

            Dreamwalker,
            BloodFeud,
            HighRoller,
            Saint,

            Warded,
            Frenzied,
            Thieving,
            Deathless,
        }

        private static Texture2D _atlas;
        private static Sprite[] _sprites;

        /// <summary>The event's card art.</summary>
        public static Sprite Of(DenEventId id) => Enum.TryParse(id.ToString(), out Glyph glyph) ? Get(glyph) : null;

        /// <summary>The gene's drawing, or null for a gene that has none here.</summary>
        public static Sprite Of(GeneId gene) => Has(gene) ? Get((Glyph)Enum.Parse(typeof(Glyph), gene.ToString())) : null;

        /// <summary>The combo's drawing, or null for a combo that has none here.</summary>
        public static Sprite Of(GeneComboId combo) => Has(combo) ? Get((Glyph)Enum.Parse(typeof(Glyph), combo.ToString())) : null;

        /// <summary>The elite trait's mark, or null for a trait that has none here.</summary>
        public static Sprite Of(EliteTrait trait) => Has(trait) ? Get((Glyph)Enum.Parse(typeof(Glyph), trait.ToString())) : null;

        public static bool Has(GeneId gene)
        {
            switch (gene)
            {
                case GeneId.ThickSkull:
                case GeneId.Grudge:
                case GeneId.Hiccups:
                case GeneId.StageFright:
                case GeneId.Sleepwalker:
                case GeneId.Pacifist:
                case GeneId.NightOwl:
                case GeneId.Fanged:
                case GeneId.Gambler:
                case GeneId.Loudmouth:
                case GeneId.WordBlind:
                case GeneId.TopsyTurvy:
                    return true;
                default:
                    return false;
            }
        }

        public static bool Has(GeneComboId combo) =>
            combo == GeneComboId.Dreamwalker || combo == GeneComboId.BloodFeud || combo == GeneComboId.HighRoller || combo == GeneComboId.Saint;

        public static bool Has(EliteTrait trait) =>
            trait == EliteTrait.Warded || trait == EliteTrait.Frenzied || trait == EliteTrait.Thieving || trait == EliteTrait.Deathless;

        /// <summary>An event takes the colour of the region it belongs to; the ones met anywhere are gold.</summary>
        public static Color ColorOf(DenEventId id)
        {
            var home = DenEventCatalog.Get(id).Home;
            if (!home.HasValue) return UiColors.Gold;
            switch (home.Value)
            {
                case BiomeId.Crypt: return Palette.Hex(0x8FB6E8);
                case BiomeId.HexLibrary: return Palette.MonkOnly;
                case BiomeId.OssuaryForge: return Palette.Flame;
                case BiomeId.ShadowCourt: return Palette.Hex(0x9AA4FF);
                default: return UiColors.Gold;
            }
        }

        /// <summary>The colour of a trait's drawing: the one its mark wears in the fight.</summary>
        public static Color ColorOf(EliteTrait trait) => GaliosDen.Game.Characters.EliteMark.ColorOf(trait);

        private static Sprite Get(Glyph glyph)
        {
            if (_atlas == null || _sprites == null) Bake();
            return _sprites[(int)glyph];
        }

        private static void Bake()
        {
            _atlas = new Texture2D(AtlasWidth, AtlasHeight, TextureFormat.RGBA32, false)
            {
                name = "Den Art",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontUnloadUnusedAsset,
            };
            var pixels = new Color32[AtlasWidth * AtlasHeight];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 0);
            var glyphs = (Glyph[])Enum.GetValues(typeof(Glyph));
            _sprites = new Sprite[glyphs.Length];
            int perRow = AtlasWidth / (Cell + Pad * 2);
            float pixel = 2f / Cell;
            for (int i = 0; i < glyphs.Length; i++)
            {
                int ox = Pad + i % perRow * (Cell + Pad * 2);
                int oy = Pad + i / perRow * (Cell + Pad * 2);
                for (int y = 0; y < Cell; y++)
                {
                    for (int x = 0; x < Cell; x++)
                    {
                        var p = new Vector2((x + 0.5f) / Cell * 2f - 1f, (y + 0.5f) / Cell * 2f - 1f);
                        float d = Shape(glyphs[i], p * 1.06f);
                        float a = Mathf.Clamp01(0.5f - d / (pixel * 1.1f));
                        pixels[(oy + y) * AtlasWidth + ox + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                    }
                }

                var sprite = Sprite.Create(_atlas, new Rect(ox, oy, Cell, Cell), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                sprite.name = "den-" + glyphs[i];
                sprite.hideFlags = HideFlags.DontUnloadUnusedAsset;
                _sprites[i] = sprite;
            }

            _atlas.SetPixels32(pixels);
            _atlas.Apply(false, true);
        }

        // ---------- Shapes: signed distances in [-1, 1], y up ----------

        private static Vector2 V(float x, float y) => new Vector2(x, y);

        private static float Shape(Glyph glyph, Vector2 p)
        {
            switch (glyph)
            {
                case Glyph.ShutGate: return ShutGate(p);
                case Glyph.CarvedHall: return CarvedHall(p);
                case Glyph.OpenLedger: return OpenLedger(p);
                case Glyph.LingeringShade: return LingeringShade(p);
                case Glyph.RankDeeper: return RankDeeper(p);
                case Glyph.BuckledPack: return BuckledPack(p);
                case Glyph.QuenchingTrough: return QuenchingTrough(p);
                case Glyph.HoodedTrader: return HoodedTrader(p);
                case Glyph.WhisperingIdol: return WhisperingIdol(p);
                case Glyph.TitheBowl: return TitheBowl(p);
                case Glyph.ThickSkull: return ThickSkull(p);
                case Glyph.Grudge: return Grudge(p);
                case Glyph.Hiccups: return Hiccups(p);
                case Glyph.StageFright: return StageFright(p);
                case Glyph.Sleepwalker: return Sleepwalker(p);
                case Glyph.Pacifist: return Pacifist(p);
                case Glyph.NightOwl: return NightOwl(p);
                case Glyph.Fanged: return Fanged(p);
                case Glyph.Gambler: return Die(p, Vector2.zero, 0.6f, 12f);
                case Glyph.Loudmouth: return Loudmouth(p);
                case Glyph.WordBlind: return WordBlind(p);
                case Glyph.TopsyTurvy: return TopsyTurvy(p);
                case Glyph.Dreamwalker: return Dreamwalker(p);
                case Glyph.BloodFeud: return BloodFeud(p);
                case Glyph.HighRoller: return HighRoller(p);
                case Glyph.Saint: return Saint(p);
                case Glyph.Warded: return Warded(p);
                case Glyph.Frenzied: return Frenzied(p);
                case Glyph.Thieving: return Thieving(p);
                default: return Deathless(p);
            }
        }

        /// <summary>An ellipse turned by <paramref name="degrees"/>; close enough to a true distance for these sizes.</summary>
        private static float Ellipse(Vector2 p, Vector2 c, Vector2 half, float degrees = 0f)
        {
            var q = Rotate(p, c, -degrees) - c;
            float k = new Vector2(q.x / half.x, q.y / half.y).magnitude;
            return (k - 1f) * Mathf.Min(half.x, half.y);
        }

        /// <summary>A falling drop: round at the bottom, pointed at the top.</summary>
        private static float Drop(Vector2 p, Vector2 c, float r) =>
            Union(Circle(p, c, r), Triangle(p, c + V(-r * 0.92f, r * 0.3f), c + V(r * 0.92f, r * 0.3f), c + V(0f, r * 2.3f)));

        private static float Die(Vector2 p, Vector2 c, float half, float degrees)
        {
            var q = Rotate(p, c, -degrees);
            float body = RoundBox(q, c, V(half, half), half * 0.28f);
            float o = half * 0.5f;
            float r = half * 0.17f;
            float pips = Union(Circle(q, c, r), Circle(q, c + V(-o, o), r), Circle(q, c + V(o, -o), r));
            pips = Union(pips, Circle(q, c + V(-o, -o), r), Circle(q, c + V(o, o), r));
            return Subtract(body, pips);
        }

        private static float ShutGate(Vector2 p)
        {
            float outer = Union(Box(p, V(0, -0.28f), V(0.68f, 0.6f)), Circle(p, V(0, 0.3f), 0.68f));
            float inner = Union(Box(p, V(0, -0.34f), V(0.48f, 0.56f)), Circle(p, V(0, 0.26f), 0.48f));
            float frame = Subtract(outer, inner);
            float bars = Union(Box(p, V(-0.24f, -0.1f), V(0.05f, 0.9f)), Box(p, V(0, -0.1f), V(0.05f, 0.9f)), Box(p, V(0.24f, -0.1f), V(0.05f, 0.9f)));
            bars = Union(bars, Box(p, V(0, 0.16f), V(0.5f, 0.045f)), Box(p, V(0, -0.3f), V(0.5f, 0.045f)));
            bars = Intersect(bars, inner);
            return Intersect(Union(frame, bars), -(p.y + 0.88f));
        }

        private static float Statue(Vector2 p, float x, float top)
        {
            float head = Circle(p, V(x, top - 0.14f), 0.14f);
            float bodyTop = top - 0.32f;
            float body = RoundBox(p, V(x, (bodyTop - 0.6f) * 0.5f), V(0.17f, (bodyTop + 0.6f) * 0.5f), 0.07f);
            float plinth = Box(p, V(x, -0.74f), V(0.25f, 0.1f));
            float order = Box(p, V(x, bodyTop - 0.2f), V(0.09f, 0.03f));
            return Subtract(Union(head, body, plinth), order);
        }

        private static float CarvedHall(Vector2 p) =>
            Union(Statue(p, -0.6f, 0.46f), Statue(p, 0f, 0.82f), Statue(p, 0.6f, 0.46f));

        private static float OpenBook(Vector2 p, Vector2 c, float s)
        {
            var l = Rotate(p, c + V(-0.42f * s, 0), -8f);
            var r = Rotate(p, c + V(0.42f * s, 0), 8f);
            float left = RoundBox(l, c + V(-0.42f * s, 0), V(0.42f, 0.56f) * s, 0.06f * s);
            float right = RoundBox(r, c + V(0.42f * s, 0), V(0.42f, 0.56f) * s, 0.06f * s);
            float spine = Box(p, c, V(0.03f * s, 0.66f * s));
            return Subtract(Union(left, right), spine);
        }

        private static float OpenLedger(Vector2 p)
        {
            var c = V(-0.08f, -0.32f);
            float book = OpenBook(p, c, 0.92f);
            float lines = Union(Box(p, c + V(-0.4f, 0.2f), V(0.22f, 0.032f)), Box(p, c + V(-0.4f, 0f), V(0.22f, 0.032f)), Box(p, c + V(-0.4f, -0.2f), V(0.22f, 0.032f)));
            lines = Union(lines, Box(p, c + V(0.38f, 0.2f), V(0.22f, 0.032f)));
            float quill = Segment(p, V(0.3f, -0.3f), V(0.56f, 0.3f), 0.035f);
            float feather = Subtract(Ellipse(p, V(0.66f, 0.56f), V(0.17f, 0.42f), -22f), Segment(p, V(0.56f, 0.3f), V(0.76f, 0.84f), 0.022f));
            return Union(Subtract(book, Union(lines, Segment(p, V(0.3f, -0.3f), V(0.56f, 0.3f), 0.09f))), quill, feather);
        }

        private static float LingeringShade(Vector2 p)
        {
            float body = Union(Circle(p, V(0, 0.22f), 0.56f), Box(p, V(0, -0.26f), V(0.56f, 0.48f)));
            float hem = Union(Circle(p, V(-0.37f, -0.78f), 0.19f), Circle(p, V(0, -0.78f), 0.19f), Circle(p, V(0.37f, -0.78f), 0.19f));
            float eyes = Union(Ellipse(p, V(-0.21f, 0.24f), V(0.1f, 0.16f)), Ellipse(p, V(0.21f, 0.24f), V(0.1f, 0.16f)));
            float mouth = Ellipse(p, V(0, -0.14f), V(0.09f, 0.12f));
            return Subtract(body, Union(hem, eyes, mouth));
        }

        private static float RankDeeper(Vector2 p)
        {
            float stairs = float.MaxValue;
            for (int i = 0; i < 4; i++)
            {
                float top = 0.2f - 0.3f * i;
                stairs = Union(stairs, Box(p, V(-0.66f + 0.44f * i, (top - 0.88f) * 0.5f), V(0.225f, (top + 0.88f) * 0.5f)));
            }

            float arrow = Union(Segment(p, V(0.5f, 0.86f), V(0.5f, 0.42f), 0.07f), Triangle(p, V(0.24f, 0.46f), V(0.76f, 0.46f), V(0.5f, 0.1f)));
            return Union(stairs, arrow);
        }

        private static float BuckledPack(Vector2 p)
        {
            float body = RoundBox(p, V(0, -0.18f), V(0.58f, 0.62f), 0.2f);
            float pockets = Union(RoundBox(p, V(-0.66f, -0.36f), V(0.12f, 0.26f), 0.1f), RoundBox(p, V(0.66f, -0.36f), V(0.12f, 0.26f), 0.1f));
            float handle = Intersect(Ring(p, V(0, 0.44f), 0.24f, 0.055f), -(p.y - 0.44f));
            float flap = Intersect(Stroke(Circle(p, V(0, 0.5f), 0.74f), 0.03f), Box(p, V(0, -0.1f), V(0.58f, 0.3f)));
            float strap = Stroke(Box(p, V(0, -0.36f), V(0.13f, 0.15f)), 0.035f);
            float pin = Box(p, V(0, -0.36f), V(0.03f, 0.12f));
            return Union(Subtract(Union(body, pockets, handle), Union(flap, strap)), pin);
        }

        private static float QuenchingTrough(Vector2 p)
        {
            float trough = RoundBox(p, V(0, -0.56f), V(0.8f, 0.22f), 0.07f);
            float legs = Union(Box(p, V(-0.56f, -0.84f), V(0.08f, 0.08f)), Box(p, V(0.56f, -0.84f), V(0.08f, 0.08f)));
            float water = Box(p, V(0, -0.47f), V(0.64f, 0.035f));
            float blade = Segment(p, V(-0.08f, -0.34f), V(0.2f, 0.42f), 0.075f);
            float guard = Segment(p, V(0.0f, 0.5f), V(0.4f, 0.36f), 0.05f);
            float grip = Segment(p, V(0.2f, 0.44f), V(0.3f, 0.76f), 0.05f);
            float pommel = Circle(p, V(0.31f, 0.8f), 0.085f);
            float steam = Union(Circle(p, V(-0.46f, -0.08f), 0.1f), Circle(p, V(-0.58f, 0.2f), 0.075f), Circle(p, V(-0.44f, 0.42f), 0.055f));
            return Union(Union(Subtract(trough, water), legs, blade), Union(guard, grip, pommel), steam);
        }

        private static float HoodedTrader(Vector2 p)
        {
            float hood = Union(Circle(p, V(0, 0.2f), 0.58f), Triangle(p, V(-0.82f, -0.84f), V(0.82f, -0.84f), V(0, 0.74f)));
            float peak = Triangle(p, V(-0.2f, 0.66f), V(0.2f, 0.66f), V(0.1f, 0.96f));
            float face = Ellipse(p, V(0, 0.1f), V(0.31f, 0.38f));
            float eyes = Union(Circle(p, V(-0.13f, 0.14f), 0.06f), Circle(p, V(0.13f, 0.14f), 0.06f));
            float tray = Box(p, V(0, -0.56f), V(0.44f, 0.035f));
            float bottles = Union(RoundBox(p, V(-0.22f, -0.42f), V(0.07f, 0.09f), 0.03f), RoundBox(p, V(0.02f, -0.4f), V(0.06f, 0.11f), 0.03f), RoundBox(p, V(0.24f, -0.42f), V(0.07f, 0.09f), 0.03f));
            return Union(Subtract(Union(hood, peak), Union(face, tray, bottles)), eyes);
        }

        private static float WhisperingIdol(Vector2 p)
        {
            float head = Circle(p, V(0, 0.36f), 0.27f);
            float body = RoundBox(p, V(0, -0.24f), V(0.3f, 0.36f), 0.14f);
            float bas = Box(p, V(0, -0.74f), V(0.42f, 0.1f));
            float eyes = Union(Box(p, V(-0.11f, 0.38f), V(0.06f, 0.028f)), Box(p, V(0.11f, 0.38f), V(0.06f, 0.028f)));
            float belly = Ring(p, V(0, -0.24f), 0.12f, 0.035f);
            float side = Mathf.Abs(p.x);
            float hum = Union(Intersect(Ring(p, V(0, 0.1f), 0.62f, 0.04f), 0.5f - side), Intersect(Ring(p, V(0, 0.1f), 0.86f, 0.04f), 0.72f - side));
            return Union(Subtract(Union(head, body, bas), Union(eyes, belly)), hum);
        }

        private static float TitheBowl(Vector2 p)
        {
            float bowl = Intersect(Circle(p, V(0, -0.14f), 0.6f), p.y + 0.14f);
            float rim = Box(p, V(0, -0.14f), V(0.68f, 0.05f));
            float foot = Union(Box(p, V(0, -0.74f), V(0.1f, 0.08f)), Box(p, V(0, -0.84f), V(0.3f, 0.06f)));
            float coin = Subtract(Circle(p, V(0, 0.4f), 0.2f), Box(p, V(0, 0.4f), V(0.03f, 0.1f)));
            float candles = Union(Box(p, V(-0.8f, 0.04f), V(0.06f, 0.2f)), Box(p, V(0.8f, 0.04f), V(0.06f, 0.2f)));
            float flames = Union(Ellipse(p, V(-0.8f, 0.4f), V(0.065f, 0.11f)), Ellipse(p, V(0.8f, 0.4f), V(0.065f, 0.11f)));
            return Union(Union(bowl, rim, foot), coin, Union(candles, flames));
        }

        private static float ThickSkull(Vector2 p)
        {
            float dome = Intersect(Circle(p, V(0, 0.02f), 0.6f), -(p.y - 0.02f));
            float dent = Circle(p, V(0.46f, 0.62f), 0.22f);
            float rim = RoundBox(p, V(0, 0f), V(0.78f, 0.085f), 0.05f);
            float knob = Circle(p, V(-0.05f, 0.68f), 0.1f);
            float face = Intersect(Circle(p, V(0, -0.22f), 0.5f), p.y + 0.14f);
            float eyes = Union(Circle(p, V(-0.19f, -0.34f), 0.07f), Circle(p, V(0.19f, -0.34f), 0.07f));
            return Union(Subtract(dome, dent), Union(rim, knob), Subtract(face, eyes));
        }

        private static float Grudge(Vector2 p)
        {
            float face = Circle(p, Vector2.zero, 0.8f);
            float brows = Union(Segment(p, V(-0.52f, 0.42f), V(-0.12f, 0.2f), 0.075f), Segment(p, V(0.52f, 0.42f), V(0.12f, 0.2f), 0.075f));
            float eyes = Union(Circle(p, V(-0.3f, 0.06f), 0.085f), Circle(p, V(0.3f, 0.06f), 0.085f));
            float mouth = Intersect(Ring(p, V(0, -0.66f), 0.3f, 0.05f), -(p.y + 0.52f));
            float paint = Union(Segment(p, V(-0.66f, -0.1f), V(-0.42f, -0.2f), 0.04f), Segment(p, V(-0.62f, -0.27f), V(-0.4f, -0.37f), 0.04f));
            paint = Union(paint, Segment(p, V(0.66f, -0.1f), V(0.42f, -0.2f), 0.04f), Segment(p, V(0.62f, -0.27f), V(0.4f, -0.37f), 0.04f));
            return Subtract(face, Union(Union(brows, eyes), mouth, paint));
        }

        private static float Hiccups(Vector2 p)
        {
            var c = V(-0.14f, -0.2f);
            float face = Union(Circle(p, c, 0.58f), Circle(p, c + V(-0.54f, -0.14f), 0.24f), Circle(p, c + V(0.54f, -0.14f), 0.24f));
            float eyes = Union(Segment(p, c + V(-0.3f, 0.2f), c + V(-0.12f, 0.14f), 0.04f), Segment(p, c + V(0.3f, 0.2f), c + V(0.12f, 0.14f), 0.04f));
            float mouth = Circle(p, c + V(0, -0.2f), 0.09f);
            float bubble = Union(Ring(p, V(0.62f, 0.6f), 0.24f, 0.05f), Circle(p, V(0.32f, 0.3f), 0.07f), Circle(p, V(0.56f, 0.66f), 0.05f));
            return Union(Subtract(face, Union(eyes, mouth)), bubble);
        }

        private static float StageFright(Vector2 p)
        {
            var c = V(0, -0.14f);
            float face = Circle(p, c, 0.64f);
            float eyes = Union(Circle(p, c + V(-0.24f, 0.12f), 0.16f), Circle(p, c + V(0.24f, 0.12f), 0.16f));
            float pupils = Union(Circle(p, c + V(-0.24f, 0.12f), 0.05f), Circle(p, c + V(0.24f, 0.12f), 0.05f));
            float mouth = Union(Segment(p, c + V(-0.2f, -0.3f), c + V(-0.07f, -0.24f), 0.035f), Segment(p, c + V(-0.07f, -0.24f), c + V(0.07f, -0.3f), 0.035f), Segment(p, c + V(0.07f, -0.3f), c + V(0.2f, -0.24f), 0.035f));
            float sweat = Union(Drop(p, V(-0.8f, 0.42f), 0.11f), Drop(p, V(0.8f, 0.3f), 0.1f), Drop(p, V(0.52f, 0.68f), 0.08f));
            return Union(Subtract(face, Union(eyes, mouth)), pupils, sweat);
        }

        private static float Sleepwalker(Vector2 p)
        {
            float face = Circle(p, V(0, -0.36f), 0.5f);
            float lids = Union(Intersect(Ring(p, V(-0.2f, -0.3f), 0.1f, 0.032f), p.y + 0.3f), Intersect(Ring(p, V(0.2f, -0.3f), 0.1f, 0.032f), p.y + 0.3f));
            float cap = Triangle(p, V(-0.5f, 0.0f), V(0.5f, 0.0f), V(0.62f, 0.74f));
            float brim = RoundBox(p, V(0, 0.0f), V(0.58f, 0.09f), 0.06f);
            float pom = Circle(p, V(0.68f, 0.74f), 0.14f);
            float z = Union(Segment(p, V(-0.86f, 0.82f), V(-0.56f, 0.82f), 0.04f), Segment(p, V(-0.56f, 0.82f), V(-0.86f, 0.46f), 0.04f), Segment(p, V(-0.86f, 0.46f), V(-0.56f, 0.46f), 0.04f));
            return Union(Union(Subtract(face, lids), cap, brim), pom, z);
        }

        private static float Pacifist(Vector2 p)
        {
            float vane = Ellipse(p, V(0.08f, 0.14f), V(0.3f, 0.74f), -33f);
            float shaft = Segment(p, V(-0.56f, -0.84f), V(0.5f, 0.8f), 0.026f);
            float slits = Union(Segment(p, V(-0.36f, -0.04f), V(-0.08f, -0.14f), 0.028f), Segment(p, V(0.22f, 0.02f), V(0.42f, 0.3f), 0.028f));
            float quill = Segment(p, V(-0.62f, -0.92f), V(-0.3f, -0.44f), 0.04f);
            return Union(Subtract(vane, Union(shaft, slits)), quill);
        }

        private static float NightOwl(Vector2 p)
        {
            float body = Ellipse(p, V(0, -0.12f), V(0.6f, 0.72f));
            float tufts = Union(Triangle(p, V(-0.56f, 0.3f), V(-0.16f, 0.52f), V(-0.52f, 0.88f)), Triangle(p, V(0.56f, 0.3f), V(0.16f, 0.52f), V(0.52f, 0.88f)));
            float eyes = Union(Circle(p, V(-0.25f, 0.14f), 0.23f), Circle(p, V(0.25f, 0.14f), 0.23f));
            float pupils = Union(Circle(p, V(-0.25f, 0.14f), 0.1f), Circle(p, V(0.25f, 0.14f), 0.1f));
            float beak = Triangle(p, V(-0.09f, -0.1f), V(0.09f, -0.1f), V(0, -0.3f));
            float chest = Union(Intersect(Ring(p, V(-0.14f, -0.44f), 0.11f, 0.028f), p.y + 0.44f), Intersect(Ring(p, V(0.14f, -0.44f), 0.11f, 0.028f), p.y + 0.44f));
            return Union(Subtract(Union(body, tufts), Union(eyes, beak, chest)), pupils);
        }

        private static float Fanged(Vector2 p)
        {
            float lips = Subtract(Ellipse(p, Vector2.zero, V(0.84f, 0.54f)), Ellipse(p, Vector2.zero, V(0.66f, 0.36f)));
            float fangs = Union(Triangle(p, V(-0.44f, 0.3f), V(-0.2f, 0.34f), V(-0.3f, -0.2f)), Triangle(p, V(0.44f, 0.3f), V(0.2f, 0.34f), V(0.3f, -0.2f)));
            float teeth = Union(Triangle(p, V(-0.2f, -0.34f), V(-0.04f, -0.36f), V(-0.12f, -0.12f)), Triangle(p, V(0.2f, -0.34f), V(0.04f, -0.36f), V(0.12f, -0.12f)));
            float drop = Drop(Rotate(p, V(0, -0.76f), 180f), V(0, -0.76f), 0.085f);
            return Union(Union(lips, fangs, teeth), drop);
        }

        private static float Loudmouth(Vector2 p)
        {
            var q = Rotate(p, Vector2.zero, -14f);
            float horn = Triangle(q, V(-0.84f, 0f), V(0.26f, 0.5f), V(0.26f, -0.5f));
            float bell = Ellipse(q, V(0.28f, 0f), V(0.12f, 0.58f));
            float mouthpiece = Box(q, V(-0.82f, 0f), V(0.06f, 0.1f));
            float band = Box(q, V(-0.3f, 0f), V(0.035f, 0.3f));
            float noise = Union(Segment(q, V(0.56f, 0.34f), V(0.86f, 0.56f), 0.045f), Segment(q, V(0.6f, 0f), V(0.94f, 0f), 0.045f), Segment(q, V(0.56f, -0.34f), V(0.86f, -0.56f), 0.045f));
            return Union(Subtract(Union(horn, bell, mouthpiece), band), noise);
        }

        private static float WordBlind(Vector2 p)
        {
            float page = RoundBox(p, Vector2.zero, V(0.62f, 0.8f), 0.08f);
            const float w = 0.036f;
            float a = Union(Segment(p, V(-0.42f, 0.56f), V(-0.28f, 0.32f), w), Segment(p, V(-0.28f, 0.32f), V(-0.14f, 0.56f), w), Ring(p, V(0.12f, 0.44f), 0.1f, w));
            a = Union(a, Segment(p, V(0.34f, 0.32f), V(0.46f, 0.56f), w));
            float b = Union(Segment(p, V(-0.44f, 0.02f), V(-0.2f, 0.02f), w), Segment(p, V(-0.32f, 0.14f), V(-0.32f, -0.1f), w), Segment(p, V(-0.04f, -0.1f), V(0.08f, 0.14f), w));
            b = Union(b, Segment(p, V(0.08f, 0.14f), V(0.2f, -0.1f), w), Ring(p, V(0.4f, 0.02f), 0.08f, w));
            float c = Union(Segment(p, V(-0.42f, -0.56f), V(-0.42f, -0.34f), w), Segment(p, V(-0.42f, -0.56f), V(-0.22f, -0.42f), w), Segment(p, V(0.0f, -0.34f), V(0.0f, -0.56f), w));
            c = Union(c, Segment(p, V(0.0f, -0.56f), V(0.16f, -0.56f), w));
            c = Union(c, Segment(p, V(0.3f, -0.36f), V(0.46f, -0.54f), w), Segment(p, V(0.46f, -0.36f), V(0.3f, -0.54f), w));
            return Subtract(page, Union(a, b, c));
        }

        private static float TopsyTurvy(Vector2 p)
        {
            float up = Union(Segment(p, V(-0.38f, -0.66f), V(-0.38f, 0.4f), 0.09f), Triangle(p, V(-0.68f, 0.36f), V(-0.08f, 0.36f), V(-0.38f, 0.84f)));
            float down = Union(Segment(p, V(0.38f, 0.66f), V(0.38f, -0.4f), 0.09f), Triangle(p, V(0.08f, -0.36f), V(0.68f, -0.36f), V(0.38f, -0.84f)));
            return Union(up, down);
        }

        private static float Dreamwalker(Vector2 p)
        {
            float moon = Subtract(Circle(p, V(-0.14f, -0.04f), 0.7f), Circle(p, V(0.16f, 0.14f), 0.6f));
            float stars = Union(Star(p, V(0.48f, 0.5f), 0.24f, 4, 0.38f), Star(p, V(0.66f, -0.3f), 0.15f, 4, 0.38f), Star(p, V(0.12f, 0.02f), 0.11f, 4, 0.38f));
            return Union(moon, stars);
        }

        private static float Blade(Vector2 p, float side)
        {
            float blade = Segment(p, V(-0.5f * side, -0.42f), V(0.62f * side, 0.7f), 0.07f);
            float guard = Segment(p, V(-0.66f * side, -0.26f), V(-0.3f * side, -0.62f), 0.055f);
            float grip = Segment(p, V(-0.5f * side, -0.44f), V(-0.72f * side, -0.66f), 0.055f);
            return Union(blade, guard, grip);
        }

        private static float BloodFeud(Vector2 p)
        {
            float blades = Union(Blade(p, 1f), Blade(p, -1f));
            float drop = Drop(p, V(0, -0.74f), 0.13f);
            return Union(blades, drop);
        }

        private static float HighRoller(Vector2 p)
        {
            var back = V(0.34f, -0.14f);
            var front = V(-0.3f, -0.36f);
            float gap = RoundBox(Rotate(p, front, 10f), front, V(0.46f, 0.46f), 0.12f);
            float dice = Union(Subtract(Die(p, back, 0.4f, 16f), gap), Die(p, front, 0.4f, -10f));
            return Union(dice, Star(p, V(-0.06f, 0.66f), 0.26f, 5, 0.45f));
        }

        private static float Saint(Vector2 p)
        {
            float head = Circle(p, V(0, 0.02f), 0.3f);
            float shoulders = Intersect(Circle(p, V(0, -0.98f), 0.66f), -(p.y + 0.9f));
            float halo = Stroke(Ellipse(p, V(0, 0.62f), V(0.42f, 0.15f)), 0.04f);
            float rays = Union(Segment(p, V(-0.66f, 0.3f), V(-0.84f, 0.42f), 0.035f), Segment(p, V(0.66f, 0.3f), V(0.84f, 0.42f), 0.035f));
            return Union(Union(head, shoulders), halo, rays);
        }

        private static float Warded(Vector2 p)
        {
            float lens = Intersect(Circle(p, V(0.42f, 0.2f), 0.86f), Circle(p, V(-0.42f, 0.2f), 0.86f));
            float shield = Intersect(lens, p.y - 0.52f);
            float rune = Union(Stroke(Diamond(p, V(0, 0.06f), 0.2f), 0.035f), Box(p, V(0, 0.06f), V(0.03f, 0.34f)));
            float side = Mathf.Abs(p.x);
            float ward = Intersect(Ring(p, V(0, 0f), 0.9f, 0.04f), 0.52f - side);
            return Union(Subtract(shield, rune), ward);
        }

        private static float Frenzied(Vector2 p)
        {
            float flame = Union(Circle(p, V(0, -0.34f), 0.5f), Triangle(p, V(-0.5f, -0.3f), V(0.0f, -0.1f), V(-0.34f, 0.5f)), Triangle(p, V(-0.3f, -0.1f), V(0.44f, -0.2f), V(0.16f, 0.92f)));
            flame = Union(flame, Triangle(p, V(0.1f, -0.1f), V(0.5f, -0.3f), V(0.56f, 0.36f)));
            float brows = Union(Segment(p, V(-0.32f, -0.16f), V(-0.08f, -0.3f), 0.05f), Segment(p, V(0.32f, -0.16f), V(0.08f, -0.3f), 0.05f));
            float eyes = Union(Circle(p, V(-0.2f, -0.38f), 0.06f), Circle(p, V(0.2f, -0.38f), 0.06f));
            float mouth = Box(p, V(0, -0.6f), V(0.16f, 0.035f));
            return Subtract(flame, Union(brows, eyes, mouth));
        }

        private static float Thieving(Vector2 p)
        {
            float bag = Union(Circle(p, V(0, -0.28f), 0.56f), Box(p, V(0, 0.3f), V(0.17f, 0.12f)), Triangle(p, V(-0.36f, 0.76f), V(0.36f, 0.76f), V(0, 0.3f)));
            float tie = Box(p, V(0, 0.3f), V(0.24f, 0.035f));
            float coin = Union(Ring(p, V(0, -0.3f), 0.24f, 0.05f), Box(p, V(0, -0.3f), V(0.035f, 0.12f)));
            float grab = Union(Segment(p, V(0.6f, 0.1f), V(0.9f, 0.34f), 0.05f), Segment(p, V(0.66f, -0.12f), V(0.96f, -0.02f), 0.05f));
            return Union(Subtract(bag, Union(tie, coin)), grab);
        }

        private static float Deathless(Vector2 p)
        {
            float skull = Union(Circle(p, V(0, 0.08f), 0.5f), RoundBox(p, V(0, -0.42f), V(0.28f, 0.2f), 0.06f));
            float eyes = Union(Circle(p, V(-0.2f, 0.02f), 0.14f), Circle(p, V(0.2f, 0.02f), 0.14f));
            float nose = Triangle(p, V(-0.07f, -0.24f), V(0.07f, -0.24f), V(0, -0.1f));
            float teeth = Union(Box(p, V(-0.1f, -0.52f), V(0.025f, 0.11f)), Box(p, V(0.1f, -0.52f), V(0.025f, 0.11f)));
            float crack = Union(Segment(p, V(0.12f, 0.6f), V(0.0f, 0.4f), 0.03f), Segment(p, V(0.0f, 0.4f), V(0.12f, 0.26f), 0.03f));
            float rise = Union(Triangle(p, V(-0.94f, -0.2f), V(-0.62f, -0.2f), V(-0.78f, 0.12f)), Triangle(p, V(0.94f, -0.2f), V(0.62f, -0.2f), V(0.78f, 0.12f)));
            rise = Union(rise, Triangle(p, V(-0.9f, -0.56f), V(-0.66f, -0.56f), V(-0.78f, -0.32f)), Triangle(p, V(0.9f, -0.56f), V(0.66f, -0.56f), V(0.78f, -0.32f)));
            return Union(Subtract(skull, Union(Union(eyes, nose), teeth, crack)), rise);
        }
    }

    /// <summary>
    /// A small framed picture from <see cref="DenArt"/>: a dark plate, a soft
    /// glow in the subject's colour and the drawing, which moves a little
    /// (a shade drifts, a die rocks, a ward pulses). Lesson cards, the Codex
    /// and the event card all show their subject with one of these.
    /// </summary>
    public sealed class DenPicture : MonoBehaviour
    {
        private enum Move
        {
            Bob,
            Sway,
            Pulse,
            Shiver,
            Flip,
        }

        private static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);
        private static readonly Color PlateColor = new Color(0.035f, 0.025f, 0.06f, 0.92f);
        private const float Pad = 6f;

        private RectTransform[] _pieces;
        private Vector2[] _homes;
        private Image _glow;
        private Image[] _sparks;
        private Color _tint;
        private Move _move;
        private float _phase;
        private float _reach;

        /// <summary>What the picture shows: "event:TitheBowl", "gene:Gambler", "combo:Saint", "trait:Warded", "events" or "sense:Seasick".</summary>
        public string Subject { get; private set; }

        public RectTransform Rect => (RectTransform)transform;

        /// <summary>An event's card art.</summary>
        public static DenPicture Event(UiContext ui, RectTransform parent, DenEventId id, Vector2 anchor, Vector2 position, Vector2 size) =>
            Build(ui, parent, DenEventCatalog.Key(id), new[] { DenArt.Of(id) }, DenArt.ColorOf(id), MoveOf(id), anchor, position, size);

        /// <summary>A gene's drawing; null for a gene <see cref="DenArt"/> has not drawn.</summary>
        public static DenPicture Gene(UiContext ui, RectTransform parent, GeneId gene, Vector2 anchor, Vector2 position, Vector2 size)
        {
            if (!DenArt.Has(gene)) return null;
            var tint = Lexicon.KindColor(GeneCatalog.Get(gene).Kind);
            return Build(ui, parent, DenLessons.GeneLessonId(gene), new[] { DenArt.Of(gene) }, tint, MoveOf(gene), anchor, position, size);
        }

        /// <summary>A combo's drawing; null for a combo <see cref="DenArt"/> has not drawn.</summary>
        public static DenPicture Combo(UiContext ui, RectTransform parent, GeneComboId combo, Vector2 anchor, Vector2 position, Vector2 size)
        {
            if (!DenArt.Has(combo)) return null;
            return Build(ui, parent, "combo:" + combo, new[] { DenArt.Of(combo) }, UiColors.Gold, Move.Pulse, anchor, position, size);
        }

        /// <summary>An elite trait's mark in its aura colour; null for a trait <see cref="DenArt"/> has not drawn.</summary>
        public static DenPicture Trait(UiContext ui, RectTransform parent, EliteTrait trait, Vector2 anchor, Vector2 position, Vector2 size)
        {
            if (!DenArt.Has(trait)) return null;
            var move = trait == EliteTrait.Frenzied ? Move.Shiver : trait == EliteTrait.Deathless ? Move.Bob : Move.Pulse;
            return Build(ui, parent, LessonCatalog.TraitId(trait), new[] { DenArt.Of(trait) }, DenArt.ColorOf(trait), move, anchor, position, size);
        }

        /// <summary>True when <see cref="ForLesson"/> has a picture for this lesson.</summary>
        public static bool Has(Lesson lesson)
        {
            if (lesson == null) return false;
            if (lesson.Kind == LessonKind.Event) return true;
            if (lesson.Kind == LessonKind.Gene && GeneOf(lesson, out var gene)) return Has(gene);
            return lesson.Kind == LessonKind.Trait && TraitOf(lesson, out var trait) && DenArt.Has(trait);
        }

        /// <summary>True when <see cref="ForGene"/> has a picture for this gene: the senses and the later genes.</summary>
        public static bool Has(GeneId gene) => SensePreview.Shows(gene) || DenArt.Has(gene);

        /// <summary>
        /// A gene's picture, centred on <paramref name="position"/> from the
        /// parent's middle: the live preview for a sense, the drawing for one
        /// of the later genes, null for the older ones.
        /// </summary>
        public static RectTransform ForGene(UiContext ui, RectTransform parent, GeneId gene, Vector2 position, Vector2 size)
        {
            if (ui == null || parent == null) return null;
            if (SensePreview.Shows(gene))
            {
                var preview = SensePreview.Build(ui, parent, gene, position, size);
                if (preview != null) return preview;
            }

            var drawn = Gene(ui, parent, gene, Mid, position, size);
            return drawn != null ? drawn.Rect : null;
        }

        /// <summary>
        /// The picture that goes with a lesson, centred on <paramref name="position"/>
        /// from the parent's middle: three event cards for the den events, the
        /// sense's live preview or the gene's drawing for a gene, the mark for
        /// one of the later elite traits. Null for every other lesson.
        /// </summary>
        public static RectTransform ForLesson(UiContext ui, RectTransform parent, Lesson lesson, Vector2 position, Vector2 size)
        {
            if (ui == null || parent == null || !Has(lesson)) return null;
            if (lesson.Kind == LessonKind.Event)
            {
                var cards = new[] { DenArt.Of(DenEventId.ShutGate), DenArt.Of(DenEventId.HoodedTrader), DenArt.Of(DenEventId.TitheBowl) };
                return Build(ui, parent, "events", cards, UiColors.Gold, Move.Bob, Mid, position, size).Rect;
            }

            if (lesson.Kind == LessonKind.Gene)
            {
                GeneOf(lesson, out var gene);
                return ForGene(ui, parent, gene, position, size);
            }

            TraitOf(lesson, out var trait);
            var mark = Trait(ui, parent, trait, Mid, position, size);
            return mark != null ? mark.Rect : null;
        }

        private static bool GeneOf(Lesson lesson, out GeneId gene)
        {
            gene = default;
            int cut = lesson.Id.IndexOf(':');
            return cut >= 0 && Enum.TryParse(lesson.Id.Substring(cut + 1), out gene);
        }

        private static bool TraitOf(Lesson lesson, out EliteTrait trait)
        {
            trait = default;
            int cut = lesson.Id.IndexOf(':');
            return cut >= 0 && Enum.TryParse(lesson.Id.Substring(cut + 1), out trait);
        }

        private static Move MoveOf(DenEventId id)
        {
            switch (id)
            {
                case DenEventId.LingeringShade:
                case DenEventId.RankDeeper:
                    return Move.Bob;
                case DenEventId.WhisperingIdol:
                case DenEventId.ShutGate:
                    return Move.Shiver;
                case DenEventId.OpenLedger:
                case DenEventId.BuckledPack:
                    return Move.Sway;
                default:
                    return Move.Pulse;
            }
        }

        private static Move MoveOf(GeneId gene)
        {
            switch (gene)
            {
                case GeneId.Hiccups:
                case GeneId.StageFright:
                case GeneId.Loudmouth:
                    return Move.Shiver;
                case GeneId.Sleepwalker:
                case GeneId.Pacifist:
                case GeneId.Gambler:
                case GeneId.WordBlind:
                    return Move.Sway;
                case GeneId.TopsyTurvy:
                    return Move.Flip;
                case GeneId.NightOwl:
                case GeneId.Fanged:
                    return Move.Bob;
                default:
                    return Move.Pulse;
            }
        }

        private static DenPicture Build(UiContext ui, RectTransform parent, string subject, Sprite[] drawings, Color tint, Move move,
            Vector2 anchor, Vector2 position, Vector2 size)
        {
            var chrome = ui.Chrome;
            var root = UiKit.Rect(parent, "DenPicture", anchor, position, size);

            // Its own canvas: the picture moves every frame and should not re-batch the card or the list around it.
            UiKit.SubCanvas(root, false);

            var plate = chrome.Sprite(root, "Plate", UiArt.FillSmall, Mid, Vector2.zero, Vector2.zero, PlateColor, true);
            Chrome.Stretch(plate.rectTransform, 0f);

            var picture = root.gameObject.AddComponent<DenPicture>();
            picture.Subject = subject;
            picture._tint = tint;
            picture._move = move;
            picture._phase = UnityEngine.Random.value * 3f;

            float inner = Mathf.Max(8f, size.y - Pad * 2f);
            int count = drawings.Length;
            float each = Mathf.Min(inner * (count > 1 ? 0.74f : 0.86f), (size.x - Pad * 2f) / count * 0.9f);
            float step = count > 1 ? Mathf.Min(each * 1.22f, (size.x - Pad * 2f - each) / (count - 1)) : 0f;
            picture._reach = each;

            picture._glow = chrome.Sprite(root, "Glow", UiArt.Glow, Mid, Vector2.zero, new Vector2(Mathf.Min(size.x, each * count * 1.7f), each * 1.7f), tint.WithAlpha(0.22f));
            picture._pieces = new RectTransform[count];
            picture._homes = new Vector2[count];
            var ink = Color.Lerp(tint, Color.white, 0.45f);
            for (int i = 0; i < count; i++)
            {
                var home = new Vector2((i - (count - 1) * 0.5f) * step, 0f);
                var image = chrome.Sprite(root, "Drawing", drawings[i], Mid, home, new Vector2(each, each), ink);
                picture._pieces[i] = image.rectTransform;
                picture._homes[i] = home;
            }

            picture._sparks = new Image[2];
            for (int i = 0; i < 2; i++)
            {
                var at = new Vector2((i == 0 ? -1f : 1f) * (size.x * 0.5f - Pad - each * 0.16f), (i == 0 ? 1f : -1f) * inner * 0.28f);
                picture._sparks[i] = chrome.Sprite(root, "Spark", UiArt.Spark, Mid, at, new Vector2(each * 0.22f, each * 0.22f), tint.WithAlpha(0.5f));
            }

            var trim = chrome.Sprite(root, "Trim", UiArt.TrimSmall, Mid, Vector2.zero, Vector2.zero, tint.WithAlpha(0.5f), true);
            Chrome.Stretch(trim.rectTransform, 1f);
            picture.Draw(picture._phase);
            return picture;
        }

        private void Update() => Draw(Time.unscaledTime + _phase);

        private void Draw(float time)
        {
            if (_pieces == null) return;
            // Reduced Motion keeps the glow breathing and holds the drawing still.
            float amount = Motion.Reduced ? 0f : 1f;
            for (int i = 0; i < _pieces.Length; i++)
            {
                var piece = _pieces[i];
                if (piece == null) continue;
                float t = time + i * 0.55f;
                var offset = Vector2.zero;
                float turn = 0f;
                float scale = 1f;
                switch (_move)
                {
                    case Move.Bob:
                        offset.y = Mathf.Sin(t * 1.7f) * _reach * 0.05f;
                        break;
                    case Move.Sway:
                        turn = Mathf.Sin(t * 1.4f) * 7f;
                        break;
                    case Move.Pulse:
                        scale = 1f + Mathf.Sin(t * 2.2f) * 0.04f;
                        break;
                    case Move.Shiver:
                    {
                        // Still for a while, then a short shake.
                        float beat = t % 2.2f;
                        float shake = beat < 0.36f ? 1f - beat / 0.36f : 0f;
                        offset.x = Mathf.Sin(t * 46f) * _reach * 0.035f * shake;
                        scale = 1f + shake * 0.05f;
                        break;
                    }
                    default:
                    {
                        // Topsy-Turvy: the drawing turns over, waits, and turns back.
                        float beat = t % 3.2f;
                        float turned = beat < 1.3f ? 0f : beat < 1.6f ? (beat - 1.3f) / 0.3f : beat < 2.9f ? 1f : 1f - (beat - 2.9f) / 0.3f;
                        turn = Mathf.SmoothStep(0f, 180f, turned);
                        break;
                    }
                }

                piece.anchoredPosition = _homes[i] + offset * amount;
                piece.localEulerAngles = new Vector3(0f, 0f, turn * amount);
                piece.localScale = Vector3.one * Mathf.Lerp(1f, scale, amount);
            }

            if (_glow != null) _glow.color = _tint.WithAlpha(0.18f + 0.08f * Mathf.Sin(time * 1.3f));
            if (_sparks == null) return;
            for (int i = 0; i < _sparks.Length; i++)
            {
                if (_sparks[i] == null) continue;
                float twinkle = Mathf.Max(0f, Mathf.Sin(time * 1.9f + i * 2.4f));
                _sparks[i].color = _tint.WithAlpha(0.12f + 0.5f * twinkle * twinkle);
            }
        }
    }
}
