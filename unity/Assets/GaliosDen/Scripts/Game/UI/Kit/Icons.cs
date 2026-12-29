using UnityEngine;
using static GaliosDen.Game.UI.Sdf;

namespace GaliosDen.Game.UI
{
    /// <summary>Every icon in the UI. White shapes, tinted where they are used.</summary>
    public enum IconId
    {
        // Tabs
        Descend,
        Family,
        Manor,
        Codex,
        Feats,
        Curses,
        Settings,

        // Classes (and their abilities)
        Knight,
        Duelist,
        Brute,
        Alchemist,
        Bard,

        // Gene kinds
        Gift,
        Burden,
        Quirk,

        // Buildings
        Barracks,
        Forge,
        Infirmary,
        Apothecary,
        TrainingYard,
        Nursery,
        Vault,
        MapRoom,

        // Modes
        Bloodline,
        Daily,
        BossRush,
        Gauntlet,
        Classic,

        // Bits
        Coin,
        Lock,
        Check,
        Reroll,
        Close,
        SoundOn,
        SoundOff,
        Motion,
        Focus,
        Heirloom,
        Escape,
        Skull,
        Candle,
        Star,
        Pause,
        ChevronLeft,
        ChevronRight,
        Crown,
        Heart,
        Flask,
        Combo,
        Plus,
        Eye,
        Book,

        // The secret boss's picture (see WrathPortrait)
        Gatekeeper,

        /// <summary>A quill pen: "this can be rewritten" (the house name).</summary>
        Quill,

        // The live side (Today)
        Flame,
        Scroll,
        Laurel,
        Sigil,
        Cloak,
        Trail,
        Shield,
        Twist,
        Podium,

        // The Pact of Damnation
        /// <summary>The Blight sigil of the pact (the live side has its own Sigil).</summary>
        Blight,
        Hourglass,
        Fang,
        /// <summary>Two linked rings: a wedding (the chronicle, the match sheet).</summary>
        Rings,
        // Gear: the Armory tab, the item silhouettes, and the things the Armory deals in
        Armory,
        GearSword,
        GearAxe,
        GearSpear,
        GearDagger,
        GearHammer,
        GearWhip,
        GearArmor,
        GearRobe,
        GearCharm,
        GearHelm,
        GearHood,
        GearBoots,
        GearRing,
        Shard,
        Satchel,
        Shrine,
        Pack,

        /// <summary>Two beamed notes: the music list (Settings).</summary>
        Music,

        // The class actives, each its own mark (the ability button, its Codex page and its tip).

        /// <summary>A shield half full: failed challenges take half damage.</summary>
        AbilityBulwark,

        /// <summary>A rapier with an arrow turning back: the blow returned fourfold.</summary>
        AbilityRiposte,

        /// <summary>A crack running down from a fist of stone: the ground shakes.</summary>
        AbilityQuake,

        /// <summary>Two small flasks: one of each potion.</summary>
        AbilityTransmute,

        /// <summary>A crescent moon and a small star: the enemy slows.</summary>
        AbilityLullaby,

        // The family's legacy (unity/DESIGN.md, "The family's legacy").

        /// <summary>A tree on a family stone, roots and three branches: what every heir inherits.</summary>
        Legacy,

        /// <summary>A heart with a gust curling round it: the killing blow turned aside.</summary>
        SecondWind,

        /// <summary>A crown over a raised blade: what a felled boss leaves the heir.</summary>
        Spoils,

        /// <summary>An arrow rising out of an open tray: a picture handed on (the run summary).</summary>
        Share,

        /// <summary>A game controller: the keys and buttons (Settings).</summary>
        Controls,

        /// <summary>A globe: other players and other devices (Settings, the house key).</summary>
        Globe,
    }

    /// <summary>The icon shapes. Each is a signed distance function in [-1, 1].</summary>
    public static class Icons
    {
        public static float Shape(IconId id, Vector2 p)
        {
            switch (id)
            {
                case IconId.Descend: return DescendShape(p);
                case IconId.Family: return FamilyShape(p);
                case IconId.Manor: return ManorShape(p);
                case IconId.Codex:
                case IconId.Book: return BookShape(p);
                case IconId.Feats: return TrophyShape(p);
                case IconId.Curses:
                case IconId.Eye: return EyeShape(p, id == IconId.Curses);
                case IconId.Settings: return CogShape(p);
                case IconId.Knight: return ShieldShape(p, true);
                case IconId.Duelist: return RapierShape(p);
                case IconId.Brute: return HammerShape(p);
                case IconId.Alchemist:
                case IconId.Flask: return FlaskShape(p);
                case IconId.Bard: return LuteShape(p);
                case IconId.Gift: return Star(p, new Vector2(0, 0), 0.92f, 4, 0.32f);
                case IconId.Burden: return WeightShape(p);
                case IconId.Quirk: return ScalesShape(p);
                case IconId.Barracks: return CrossedSwords(p);
                case IconId.Forge: return AnvilShape(p);
                case IconId.Infirmary: return Subtract(HeartShape(p), Union(Box(p, new Vector2(0, 0.05f), new Vector2(0.09f, 0.3f)), Box(p, new Vector2(0, 0.05f), new Vector2(0.3f, 0.09f))));
                case IconId.Apothecary: return MortarShape(p);
                case IconId.TrainingYard: return TargetShape(p);
                case IconId.Nursery: return SproutShape(p);
                case IconId.Vault: return ChestShape(p);
                case IconId.MapRoom: return CompassShape(p);
                case IconId.Bloodline: return BannerShape(p);
                case IconId.Daily: return SunShape(p);
                case IconId.BossRush:
                case IconId.Crown: return CrownShape(p);
                case IconId.Gauntlet: return ChevronsShape(p);
                case IconId.Classic: return SwordShape(p, 45f);
                case IconId.Coin: return Subtract(Circle(p, 0.86f), Stroke(Circle(p, 0.6f), 0.06f));
                case IconId.Lock: return LockShape(p);
                case IconId.Check: return Union(Segment(p, new Vector2(-0.62f, 0.02f), new Vector2(-0.18f, -0.45f), 0.14f), Segment(p, new Vector2(-0.18f, -0.45f), new Vector2(0.66f, 0.5f), 0.14f));
                case IconId.Reroll: return RerollShape(p);
                case IconId.Close: return Union(Segment(p, new Vector2(-0.55f, -0.55f), new Vector2(0.55f, 0.55f), 0.13f), Segment(p, new Vector2(-0.55f, 0.55f), new Vector2(0.55f, -0.55f), 0.13f));
                case IconId.SoundOn: return Union(SpeakerShape(p), Intersect(Ring(p, new Vector2(0.05f, 0), 0.5f, 0.07f), p.x - 0.3f), Intersect(Ring(p, new Vector2(0.05f, 0), 0.8f, 0.07f), p.x - 0.4f));
                case IconId.SoundOff: return Union(SpeakerShape(p), Segment(p, new Vector2(0.34f, -0.34f), new Vector2(0.92f, 0.34f), 0.125f), Segment(p, new Vector2(0.34f, 0.34f), new Vector2(0.92f, -0.34f), 0.125f));
                case IconId.Motion: return MotionShape(p);
                case IconId.Focus: return Diamond(p, Vector2.zero, 0.86f);
                case IconId.Heirloom: return GemShape(p);
                case IconId.Escape: return EscapeShape(p);
                case IconId.Share: return ShareShape(p);
                case IconId.Skull: return SkullShape(p);
                case IconId.Candle: return CandleShape(p);
                case IconId.Star: return Star(p, new Vector2(0, -0.04f), 0.92f, 5, 0.45f);
                case IconId.Pause: return Union(RoundBox(p, new Vector2(-0.3f, 0), new Vector2(0.17f, 0.62f), 0.06f), RoundBox(p, new Vector2(0.3f, 0), new Vector2(0.17f, 0.62f), 0.06f));
                case IconId.ChevronLeft: return Union(Segment(p, new Vector2(0.3f, 0.6f), new Vector2(-0.3f, 0f), 0.13f), Segment(p, new Vector2(-0.3f, 0f), new Vector2(0.3f, -0.6f), 0.13f));
                case IconId.ChevronRight: return Union(Segment(p, new Vector2(-0.3f, 0.6f), new Vector2(0.3f, 0f), 0.13f), Segment(p, new Vector2(0.3f, 0f), new Vector2(-0.3f, -0.6f), 0.13f));
                case IconId.Heart: return HeartShape(p);
                case IconId.Combo: return Union(Ring(p, new Vector2(-0.28f, 0), 0.42f, 0.1f), Ring(p, new Vector2(0.28f, 0), 0.42f, 0.1f));
                case IconId.Plus: return Union(Box(p, Vector2.zero, new Vector2(0.13f, 0.62f)), Box(p, Vector2.zero, new Vector2(0.62f, 0.13f)));
                case IconId.Gatekeeper: return GatekeeperShape(p);

                case IconId.Quill: return QuillShape(p);
                case IconId.Flame: return FlameShape(p);
                case IconId.Scroll: return ScrollShape(p);
                case IconId.Laurel: return LaurelShape(p);
                case IconId.Sigil: return SigilShape(p);
                case IconId.Cloak: return CloakShape(p);
                case IconId.Trail: return TrailShape(p);
                case IconId.Shield: return ShieldShape(p, false);
                case IconId.Twist: return TwistShape(p);
                case IconId.Podium: return PodiumShape(p);
                case IconId.Blight: return BlightShape(p);
                case IconId.Hourglass: return HourglassShape(p);
                case IconId.Fang: return FangShape(p);
                case IconId.Rings: return Union(Ring(p, new Vector2(-0.26f, -0.12f), 0.4f, 0.09f), Ring(p, new Vector2(0.26f, -0.02f), 0.4f, 0.09f), Diamond(p, new Vector2(0.26f, 0.52f), 0.16f));
                case IconId.Armory: return ArmoryShape(p);
                case IconId.GearSword: return SwordShape(p, 30f);
                case IconId.GearAxe: return AxeShape(p);
                case IconId.GearSpear: return SpearShape(p);
                case IconId.GearDagger: return DaggerShape(p);
                case IconId.GearHammer: return HammerShape(p);
                case IconId.GearWhip: return WhipShape(p);
                case IconId.GearArmor: return BreastplateShape(p);
                case IconId.GearRobe: return RobeShape(p);
                case IconId.GearCharm: return AmuletShape(p);
                case IconId.GearHelm: return HelmShape(p);
                case IconId.GearHood: return HoodShape(p);
                case IconId.GearBoots: return BootShape(p);
                case IconId.GearRing: return Union(Ring(p, new Vector2(0, -0.22f), 0.5f, 0.1f), Diamond(p, new Vector2(0, 0.52f), 0.34f));
                case IconId.Shard: return ShardShape(p);
                case IconId.Satchel: return SatchelShape(p);
                case IconId.Shrine: return ShrineShape(p);
                case IconId.Pack: return PackShape(p);
                case IconId.Music: return MusicShape(p);
                case IconId.AbilityBulwark: return BulwarkShape(p);
                case IconId.AbilityRiposte: return RiposteShape(p);
                case IconId.AbilityQuake: return QuakeShape(p);
                case IconId.AbilityTransmute: return TransmuteShape(p);
                case IconId.AbilityLullaby: return LullabyShape(p);
                case IconId.Legacy: return LegacyShape(p);
                case IconId.SecondWind: return SecondWindShape(p);
                case IconId.Spoils: return SpoilsShape(p);
                case IconId.Controls: return ControllerShape(p);
                case IconId.Globe: return GlobeShape(p);
                default: return Circle(p, 0.5f);
            }
        }

        // ---------- Shapes ----------

        /// <summary>A ring, the lens of one meridian inside it, and the equator.</summary>
        private static float GlobeShape(Vector2 p)
        {
            float lens = Intersect(Circle(p, new Vector2(0.665f, 0), 1.025f), Circle(p, new Vector2(-0.665f, 0), 1.025f));
            return Union(Ring(p, Vector2.zero, 0.78f, 0.09f), Stroke(lens, 0.07f), Segment(p, new Vector2(-0.74f, 0), new Vector2(0.74f, 0), 0.07f));
        }

        /// <summary>A feather leaning right with its shaft running down to a cut nib at lower left.</summary>
        private static float QuillShape(Vector2 p)
        {
            // The vane is the lens where two circles overlap, along the feather's axis.
            var middle = new Vector2(0.3f, 0.32f);
            var across = new Vector2(-0.73f, 0.68f);
            float vane = Intersect(Circle(p, middle + across * 0.62f, 0.9f), Circle(p, middle - across * 0.62f, 0.9f));
            float notch = Triangle(p, new Vector2(0.5f, -0.02f), new Vector2(0.2f, -0.02f), new Vector2(0.36f, 0.2f));
            float shaft = Segment(p, new Vector2(-0.7f, -0.74f), middle, 0.055f);
            float nib = Triangle(p, new Vector2(-0.88f, -0.92f), new Vector2(-0.64f, -0.5f), new Vector2(-0.48f, -0.66f));
            return Union(Subtract(vane, notch), shaft, nib);
        }

        private static float DescendShape(Vector2 p)
        {
            float arch = Union(Box(p, new Vector2(0, -0.28f), new Vector2(0.62f, 0.58f)), Circle(p, new Vector2(0, 0.28f), 0.62f));
            float inner = Union(Box(p, new Vector2(0, -0.34f), new Vector2(0.46f, 0.56f)), Circle(p, new Vector2(0, 0.26f), 0.46f));
            float frame = Subtract(arch, inner);
            float stair1 = Box(p, new Vector2(-0.18f, -0.74f), new Vector2(0.28f, 0.08f));
            float stair2 = Box(p, new Vector2(0.06f, -0.52f), new Vector2(0.24f, 0.07f));
            float arrow = Union(Segment(p, new Vector2(0, 0.42f), new Vector2(0, -0.22f), 0.08f),
                Union(Segment(p, new Vector2(-0.2f, -0.02f), new Vector2(0, -0.24f), 0.08f), Segment(p, new Vector2(0.2f, -0.02f), new Vector2(0, -0.24f), 0.08f)));
            return Union(frame, Union(stair1, stair2), arrow);
        }

        private static float FamilyShape(Vector2 p)
        {
            float trunk = Segment(p, new Vector2(0, -0.86f), new Vector2(0, -0.05f), 0.09f);
            float left = Segment(p, new Vector2(0, -0.35f), new Vector2(-0.5f, 0.12f), 0.07f);
            float right = Segment(p, new Vector2(0, -0.2f), new Vector2(0.5f, 0.2f), 0.07f);
            float top = Segment(p, new Vector2(0, -0.1f), new Vector2(0, 0.38f), 0.07f);
            float nodes = Union(Circle(p, new Vector2(-0.56f, 0.2f), 0.22f), Circle(p, new Vector2(0.56f, 0.28f), 0.22f), Circle(p, new Vector2(0, 0.58f), 0.26f));
            float root = Box(p, new Vector2(0, -0.86f), new Vector2(0.34f, 0.07f));
            return Union(Union(trunk, left, right), Union(top, nodes, root));
        }

        private static float ManorShape(Vector2 p)
        {
            float roof = Triangle(p, new Vector2(-0.88f, 0.08f), new Vector2(0.88f, 0.08f), new Vector2(0, 0.78f));
            float body = Box(p, new Vector2(0, -0.38f), new Vector2(0.62f, 0.46f));
            float chimney = Box(p, new Vector2(0.48f, 0.5f), new Vector2(0.09f, 0.22f));
            float door = Union(Box(p, new Vector2(0, -0.62f), new Vector2(0.17f, 0.24f)), Circle(p, new Vector2(0, -0.38f), 0.17f));
            float window = Box(p, new Vector2(0, 0.24f), new Vector2(0.11f, 0.1f));
            return Subtract(Union(roof, body, chimney), Union(door, window));
        }

        private static float BookShape(Vector2 p)
        {
            var l = Rotate(p, new Vector2(-0.42f, 0), -8f);
            var r = Rotate(p, new Vector2(0.42f, 0), 8f);
            float left = RoundBox(l, new Vector2(-0.42f, 0), new Vector2(0.42f, 0.6f), 0.06f);
            float right = RoundBox(r, new Vector2(0.42f, 0), new Vector2(0.42f, 0.6f), 0.06f);
            float pages = Union(left, right);
            float spine = Box(p, new Vector2(0, -0.02f), new Vector2(0.03f, 0.7f));
            float lines = Union(Box(l, new Vector2(-0.42f, 0.22f), new Vector2(0.24f, 0.035f)), Box(l, new Vector2(-0.42f, 0f), new Vector2(0.24f, 0.035f)), Box(r, new Vector2(0.42f, 0.22f), new Vector2(0.24f, 0.035f)));
            lines = Union(lines, Box(r, new Vector2(0.42f, 0f), new Vector2(0.24f, 0.035f)), Box(l, new Vector2(-0.42f, -0.22f), new Vector2(0.24f, 0.035f)));
            return Subtract(pages, Union(spine, lines));
        }

        private static float TrophyShape(Vector2 p)
        {
            float cup = Intersect(Circle(p, new Vector2(0, 0.42f), 0.6f), p.y - 0.62f);
            cup = Intersect(cup, -(p.y + 0.3f));
            float rim = Box(p, new Vector2(0, 0.66f), new Vector2(0.62f, 0.07f));
            float handles = Union(Intersect(Ring(p, new Vector2(-0.6f, 0.36f), 0.22f, 0.06f), p.x + 0.58f), Intersect(Ring(p, new Vector2(0.6f, 0.36f), 0.22f, 0.06f), -(p.x - 0.58f)));
            float stem = Box(p, new Vector2(0, -0.4f), new Vector2(0.09f, 0.2f));
            float bas = RoundBox(p, new Vector2(0, -0.72f), new Vector2(0.4f, 0.12f), 0.04f);
            float star = Star(p, new Vector2(0, 0.28f), 0.22f, 5, 0.45f);
            return Subtract(Union(Union(cup, rim, handles), stem, bas), star);
        }

        private static float EyeShape(Vector2 p, bool hex)
        {
            float lid = Intersect(Circle(p, new Vector2(0, -0.62f), 1.05f), Circle(p, new Vector2(0, 0.62f), 1.05f));
            float iris = Circle(p, Vector2.zero, 0.3f);
            float pupil = hex ? Box(p, Vector2.zero, new Vector2(0.06f, 0.24f)) : Circle(p, Vector2.zero, 0.12f);
            float eye = Subtract(Subtract(lid, Circle(p, Vector2.zero, 0.36f)), pupil);
            eye = Union(eye, Subtract(iris, pupil));
            if (!hex) return eye;
            float rays = Union(Segment(p, new Vector2(0, 0.6f), new Vector2(0, 0.9f), 0.06f), Segment(p, new Vector2(-0.5f, 0.48f), new Vector2(-0.68f, 0.72f), 0.06f), Segment(p, new Vector2(0.5f, 0.48f), new Vector2(0.68f, 0.72f), 0.06f));
            return Union(eye, rays);
        }

        private static float CogShape(Vector2 p)
        {
            float body = Circle(p, 0.62f);
            float teeth = float.MaxValue;
            for (int i = 0; i < 8; i++)
            {
                var q = Rotate(p, Vector2.zero, i * 45f);
                teeth = Mathf.Min(teeth, RoundBox(q, new Vector2(0, 0.72f), new Vector2(0.15f, 0.2f), 0.04f));
            }

            return Subtract(Union(body, teeth), Circle(p, 0.26f));
        }

        // ---------- Gear ----------

        /// <summary>A plain shield over a sword: the Armory's door sign.</summary>
        private static float ArmoryShape(Vector2 p)
        {
            var q = p / 0.78f;
            float shield = ShieldShape(q + new Vector2(0, 0.06f), false) * 0.78f;
            float sword = SwordShape(p, 45f);
            return Union(Subtract(sword, shield - 0.07f), shield);
        }

        private static float AxeShape(Vector2 p)
        {
            var q = Rotate(p, Vector2.zero, -28f);
            float handle = Segment(q, new Vector2(0, -0.9f), new Vector2(0, 0.82f), 0.07f);
            float wedge = Triangle(q, new Vector2(-0.02f, 0.42f), new Vector2(0.86f, 1.02f), new Vector2(0.86f, -0.18f));
            float blade = Intersect(wedge, Circle(q, new Vector2(0, 0.42f), 0.7f));
            float poll = RoundBox(q, new Vector2(-0.16f, 0.42f), new Vector2(0.12f, 0.14f), 0.04f);
            float wrap = Box(q, new Vector2(0, -0.6f), new Vector2(0.11f, 0.14f));
            return Union(Union(handle, blade, poll), wrap);
        }

        private static float SpearShape(Vector2 p)
        {
            var q = Rotate(p, Vector2.zero, -35f);
            float shaft = Segment(q, new Vector2(0, -0.94f), new Vector2(0, 0.36f), 0.05f);
            float head = Intersect(Circle(q, new Vector2(-0.3f, 0.6f), 0.46f), Circle(q, new Vector2(0.3f, 0.6f), 0.46f));
            float bar = RoundBox(q, new Vector2(0, 0.22f), new Vector2(0.2f, 0.045f), 0.02f);
            float butt = Circle(q, new Vector2(0, -0.92f), 0.08f);
            return Union(Union(shaft, head, bar), butt);
        }

        private static float DaggerShape(Vector2 p)
        {
            var q = Rotate(p, Vector2.zero, -40f);
            float blade = Triangle(q, new Vector2(-0.15f, -0.12f), new Vector2(0.15f, -0.12f), new Vector2(0, 0.9f));
            float guard = RoundBox(q, new Vector2(0, -0.16f), new Vector2(0.32f, 0.06f), 0.03f);
            float grip = Box(q, new Vector2(0, -0.46f), new Vector2(0.065f, 0.24f));
            float pommel = Circle(q, new Vector2(0, -0.78f), 0.11f);
            return Union(Union(blade, guard, grip), pommel);
        }

        private static float WhipShape(Vector2 p)
        {
            float handle = Segment(p, new Vector2(-0.82f, -0.82f), new Vector2(-0.46f, -0.4f), 0.1f);
            float outer = Subtract(Ring(p, new Vector2(0.08f, 0.1f), 0.62f, 0.055f), Triangle(p, new Vector2(0.08f, 0.1f), new Vector2(-0.2f, -0.9f), new Vector2(-0.9f, -0.2f)));
            float lead = Segment(p, new Vector2(-0.46f, -0.4f), new Vector2(-0.4f, -0.28f), 0.055f);
            float inner = Intersect(Ring(p, new Vector2(0.16f, 0.06f), 0.32f, 0.05f), 0.02f - p.y + (p.x - 0.16f) * 0.4f);
            float tail = Segment(p, new Vector2(0.16f, -0.26f), new Vector2(0.52f, -0.16f), 0.045f);
            float tip = Circle(p, new Vector2(0.56f, -0.14f), 0.08f);
            return Union(Union(handle, outer, lead), Union(inner, tail, tip));
        }

        private static float BreastplateShape(Vector2 p)
        {
            var a = new Vector2(Mathf.Abs(p.x), p.y);
            float torso = RoundBox(p, new Vector2(0, -0.14f), new Vector2(0.56f, 0.7f), 0.24f);
            float neck = Circle(p, new Vector2(0, 0.82f), 0.3f);
            float arm = Circle(a, new Vector2(0.84f, 0.3f), 0.32f);
            float pad = Circle(a, new Vector2(0.56f, 0.52f), 0.24f);
            float ridge = Box(p, new Vector2(0, -0.12f), new Vector2(0.025f, 0.46f));
            float belt = Box(p, new Vector2(0, -0.52f), new Vector2(0.6f, 0.03f));
            float plate = Subtract(Subtract(torso, Union(neck, arm)), Union(ridge, belt));
            return Union(plate, Subtract(pad, neck));
        }

        private static float RobeShape(Vector2 p)
        {
            var a = new Vector2(Mathf.Abs(p.x), p.y);
            float body = Intersect(Triangle(p, new Vector2(0, 1.5f), new Vector2(-0.74f, -0.86f), new Vector2(0.74f, -0.86f)), p.y - 0.66f);
            float sleeve = Segment(a, new Vector2(0.26f, 0.48f), new Vector2(0.78f, -0.08f), 0.17f);
            float collar = Triangle(p, new Vector2(-0.2f, 0.7f), new Vector2(0.2f, 0.7f), new Vector2(0, 0.14f));
            float sash = Box(p, new Vector2(0, -0.2f), new Vector2(0.7f, 0.035f));
            float fold = Segment(p, new Vector2(0, -0.3f), new Vector2(0.1f, -0.86f), 0.02f);
            return Subtract(Union(body, sleeve), Union(collar, sash, fold));
        }

        private static float AmuletShape(Vector2 p)
        {
            var a = new Vector2(Mathf.Abs(p.x), p.y);
            float cord = Segment(a, new Vector2(0.56f, 0.9f), new Vector2(0.06f, 0.16f), 0.04f);
            float loop = Ring(p, new Vector2(0, 0.14f), 0.1f, 0.04f);
            float stone = Diamond(p, new Vector2(0, -0.38f), 0.54f);
            float facet = Stroke(Diamond(p, new Vector2(0, -0.38f), 0.26f), 0.03f);
            return Union(Union(cord, loop), Subtract(stone, facet));
        }

        private static float HelmShape(Vector2 p)
        {
            var a = new Vector2(Mathf.Abs(p.x), p.y);
            float dome = Intersect(Circle(p, new Vector2(0, -0.02f), 0.76f), -0.1f - p.y);
            float brim = RoundBox(p, new Vector2(0, -0.12f), new Vector2(0.82f, 0.07f), 0.03f);
            float cheek = RoundBox(a, new Vector2(0.54f, -0.5f), new Vector2(0.2f, 0.36f), 0.08f);
            float nasal = RoundBox(p, new Vector2(0, -0.42f), new Vector2(0.075f, 0.34f), 0.03f);
            float crest = RoundBox(p, new Vector2(0, 0.74f), new Vector2(0.06f, 0.16f), 0.03f);
            float rivet = Circle(a, new Vector2(0.5f, -0.12f), 0.035f);
            return Subtract(Union(Union(dome, brim, cheek), nasal, crest), rivet);
        }

        private static float HoodShape(Vector2 p)
        {
            float cloth = Intersect(Circle(p, new Vector2(0, 0.02f), 0.84f), Triangle(p, new Vector2(0, 1.5f), new Vector2(-1.05f, -0.9f), new Vector2(1.05f, -0.9f)));
            float drape = RoundBox(p, new Vector2(0, -0.74f), new Vector2(0.74f, 0.12f), 0.1f);
            float face = Circle(new Vector2(p.x * 1.32f, p.y + 0.1f), 0.46f) / 1.32f;
            float clasp = Diamond(p, new Vector2(0, -0.72f), 0.09f);
            return Subtract(Union(cloth, drape), Union(face, clasp));
        }

        private static float BootShape(Vector2 p)
        {
            float shaft = RoundBox(p, new Vector2(-0.2f, 0.16f), new Vector2(0.27f, 0.6f), 0.08f);
            float foot = RoundBox(p, new Vector2(0.1f, -0.56f), new Vector2(0.6f, 0.22f), 0.16f);
            float cuff = RoundBox(p, new Vector2(-0.2f, 0.76f), new Vector2(0.35f, 0.1f), 0.04f);
            float heel = Box(p, new Vector2(-0.34f, -0.82f), new Vector2(0.16f, 0.08f));
            float sole = Box(p, new Vector2(0.1f, -0.7f), new Vector2(0.72f, 0.025f));
            float strap = Box(p, new Vector2(-0.2f, -0.2f), new Vector2(0.3f, 0.03f));
            return Subtract(Union(Union(shaft, foot, cuff), heel), Union(sole, strap));
        }

        /// <summary>A splinter of crystal and a chip beside it: what a duplicate breaks into.</summary>
        private static float ShardShape(Vector2 p)
        {
            float upper = Triangle(p, new Vector2(-0.16f, 0.92f), new Vector2(0.34f, 0.1f), new Vector2(-0.5f, -0.16f));
            float lower = Triangle(p, new Vector2(0.34f, 0.1f), new Vector2(-0.5f, -0.16f), new Vector2(0.02f, -0.92f));
            float facet = Union(Segment(p, new Vector2(-0.16f, 0.92f), new Vector2(0.02f, -0.92f), 0.022f), Segment(p, new Vector2(-0.5f, -0.16f), new Vector2(0.34f, 0.1f), 0.022f));
            float chip = Triangle(p, new Vector2(0.52f, 0.8f), new Vector2(0.86f, 0.36f), new Vector2(0.5f, 0.3f));
            float crumb = Diamond(p, new Vector2(0.62f, -0.46f), 0.16f);
            return Union(Subtract(Union(upper, lower), facet), chip, crumb);
        }

        private static float SatchelShape(Vector2 p)
        {
            float body = RoundBox(p, new Vector2(0, -0.26f), new Vector2(0.74f, 0.56f), 0.2f);
            float strap = Intersect(Ring(p, new Vector2(0, 0.26f), 0.56f, 0.07f), 0.26f - p.y);
            float seam = Stroke(Circle(p, new Vector2(0, 1.02f), 1.1f), 0.03f);
            float buckle = Stroke(RoundBox(p, new Vector2(0, -0.16f), new Vector2(0.1f, 0.14f), 0.03f), 0.03f);
            return Union(Subtract(body, Union(seam, buckle)), strap);
        }

        /// <summary>An altar stone with a flame on it and two sparks.</summary>
        private static float ShrineShape(Vector2 p)
        {
            float foot = RoundBox(p, new Vector2(0, -0.76f), new Vector2(0.7f, 0.12f), 0.04f);
            float pillar = Box(p, new Vector2(0, -0.36f), new Vector2(0.3f, 0.3f));
            float slab = RoundBox(p, new Vector2(0, 0.02f), new Vector2(0.54f, 0.09f), 0.03f);
            float flame = Intersect(Circle(p, new Vector2(-0.22f, 0.5f), 0.44f), Circle(p, new Vector2(0.22f, 0.5f), 0.44f));
            float core = Intersect(Circle(p, new Vector2(-0.12f, 0.38f), 0.22f), Circle(p, new Vector2(0.12f, 0.38f), 0.22f));
            float sparks = Union(Star(p, new Vector2(0.64f, 0.66f), 0.17f, 4, 0.3f), Star(p, new Vector2(-0.64f, 0.44f), 0.13f, 4, 0.3f));
            float rune = Diamond(p, new Vector2(0, -0.38f), 0.12f);
            return Union(Subtract(Union(foot, pillar, slab), rune), Subtract(flame, core), sparks);
        }

        /// <summary>A lidded crate tied with a ribbon.</summary>
        private static float PackShape(Vector2 p)
        {
            var a = new Vector2(Mathf.Abs(p.x), p.y);
            float box = RoundBox(p, new Vector2(0, -0.26f), new Vector2(0.7f, 0.56f), 0.07f);
            float lid = RoundBox(p, new Vector2(0, 0.42f), new Vector2(0.8f, 0.13f), 0.05f);
            float gap = Box(p, new Vector2(0, 0.28f), new Vector2(0.9f, 0.022f));
            float ribbon = Box(a, new Vector2(0.14f, -0.14f), new Vector2(0.022f, 0.8f));
            float bow = Ring(a, new Vector2(0.2f, 0.74f), 0.15f, 0.055f);
            float knot = Circle(p, new Vector2(0, 0.62f), 0.09f);
            return Union(Subtract(Union(box, lid), Union(gap, ribbon)), bow, knot);
        }

        private static float ShieldShape(Vector2 p, bool emblem)
        {
            float top = Box(p, new Vector2(0, 0.42f), new Vector2(0.7f, 0.42f));
            float bottom = Intersect(Circle(p, new Vector2(-0.62f, 0.3f), 1.3f), Circle(p, new Vector2(0.62f, 0.3f), 1.3f));
            bottom = Intersect(bottom, p.y - 0.42f);
            float shield = Intersect(Union(top, bottom), p.y - 0.84f);
            if (!emblem) return shield;
            float inner = Stroke(Intersect(Union(Box(p, new Vector2(0, 0.38f), new Vector2(0.52f, 0.34f)), Intersect(Intersect(Circle(p, new Vector2(-0.48f, 0.3f), 1.1f), Circle(p, new Vector2(0.48f, 0.3f), 1.1f)), p.y - 0.42f)), p.y - 0.7f), 0.035f);
            float cross = Union(Box(p, new Vector2(0, 0.06f), new Vector2(0.07f, 0.44f)), Box(p, new Vector2(0, 0.2f), new Vector2(0.34f, 0.07f)));
            return Subtract(shield, Union(inner, cross));
        }

        private static float RapierShape(Vector2 p)
        {
            var q = Rotate(p, Vector2.zero, -45f);
            float blade = Segment(q, new Vector2(0, -0.2f), new Vector2(0, 0.95f), 0.05f);
            float guard = Intersect(Ring(q, new Vector2(0, -0.28f), 0.26f, 0.06f), q.y + 0.2f);
            float bar = Box(q, new Vector2(0, -0.26f), new Vector2(0.34f, 0.05f));
            float grip = Box(q, new Vector2(0, -0.55f), new Vector2(0.07f, 0.2f));
            float pommel = Circle(q, new Vector2(0, -0.82f), 0.11f);
            return Union(Union(blade, guard, bar), grip, pommel);
        }

        private static float HammerShape(Vector2 p)
        {
            var q = Rotate(p, Vector2.zero, -35f);
            float handle = Segment(q, new Vector2(0, -0.9f), new Vector2(0, 0.45f), 0.08f);
            float head = RoundBox(q, new Vector2(0, 0.5f), new Vector2(0.58f, 0.24f), 0.06f);
            float bands = Union(Box(q, new Vector2(-0.38f, 0.5f), new Vector2(0.04f, 0.3f)), Box(q, new Vector2(0.38f, 0.5f), new Vector2(0.04f, 0.3f)));
            float wrap = Box(q, new Vector2(0, -0.6f), new Vector2(0.12f, 0.18f));
            return Union(Union(handle, head, bands), wrap);
        }

        private static float FlaskShape(Vector2 p)
        {
            float bulb = Circle(p, new Vector2(0, -0.3f), 0.56f);
            float neck = Box(p, new Vector2(0, 0.38f), new Vector2(0.16f, 0.3f));
            float lip = RoundBox(p, new Vector2(0, 0.72f), new Vector2(0.27f, 0.08f), 0.03f);
            float flask = Union(bulb, neck, lip);
            float liquidLine = Intersect(Stroke(Circle(p, new Vector2(0, -0.3f), 0.4f), 0.05f), p.y + 0.18f);
            float bubbles = Union(Circle(p, new Vector2(-0.14f, -0.36f), 0.08f), Circle(p, new Vector2(0.16f, -0.46f), 0.06f));
            return Subtract(flask, Union(liquidLine, bubbles));
        }

        private static float LuteShape(Vector2 p)
        {
            var q = Rotate(p, Vector2.zero, -30f);
            float body = Union(Circle(q, new Vector2(0, -0.42f), 0.46f), Circle(q, new Vector2(0, -0.08f), 0.32f));
            float neck = Box(q, new Vector2(0, 0.45f), new Vector2(0.09f, 0.4f));
            float head = RoundBox(Rotate(q, new Vector2(0, 0.88f), -25f), new Vector2(0, 0.88f), new Vector2(0.12f, 0.14f), 0.04f);
            float hole = Circle(q, new Vector2(0, -0.28f), 0.13f);
            float bridge = Box(q, new Vector2(0, -0.62f), new Vector2(0.18f, 0.04f));
            return Subtract(Union(body, neck, head), Union(hole, bridge));
        }

        private static float WeightShape(Vector2 p)
        {
            float body = Intersect(Triangle(p, new Vector2(-0.78f, -0.78f), new Vector2(0.78f, -0.78f), new Vector2(0, 0.9f)), p.y - 0.24f);
            body = Union(body, RoundBox(p, new Vector2(0, -0.27f), new Vector2(0.74f, 0.52f), 0.12f));
            body = Intersect(body, p.y - 0.24f);
            float handle = Ring(p, new Vector2(0, 0.46f), 0.26f, 0.08f);
            float mark = Box(p, new Vector2(0, -0.3f), new Vector2(0.26f, 0.06f));
            return Subtract(Union(body, handle), mark);
        }

        private static float ScalesShape(Vector2 p)
        {
            float post = Box(p, new Vector2(0, -0.12f), new Vector2(0.06f, 0.72f));
            float beam = Segment(p, new Vector2(-0.72f, 0.48f), new Vector2(0.72f, 0.48f), 0.06f);
            float top = Circle(p, new Vector2(0, 0.62f), 0.1f);
            float baseBar = Box(p, new Vector2(0, -0.82f), new Vector2(0.4f, 0.06f));
            float leftPan = Intersect(Circle(p, new Vector2(-0.6f, 0.02f), 0.3f), p.y - 0.02f);
            float rightPan = Intersect(Circle(p, new Vector2(0.6f, 0.02f), 0.3f), p.y - 0.02f);
            float strings = Union(Segment(p, new Vector2(-0.72f, 0.48f), new Vector2(-0.86f, 0.02f), 0.03f), Segment(p, new Vector2(-0.72f, 0.48f), new Vector2(-0.34f, 0.02f), 0.03f));
            strings = Union(strings, Segment(p, new Vector2(0.72f, 0.48f), new Vector2(0.86f, 0.02f), 0.03f), Segment(p, new Vector2(0.72f, 0.48f), new Vector2(0.34f, 0.02f), 0.03f));
            return Union(Union(post, beam, top), Union(baseBar, leftPan, rightPan), strings);
        }

        private static float CrossedSwords(Vector2 p)
        {
            return Union(SwordShape(p, 45f), SwordShape(new Vector2(-p.x, p.y), 45f));
        }

        private static float SwordShape(Vector2 p, float degrees)
        {
            var q = Rotate(p, Vector2.zero, -degrees);
            float blade = Box(q, new Vector2(0, 0.24f), new Vector2(0.08f, 0.6f));
            float tip = Diamond(q, new Vector2(0, 0.84f), 0.08f);
            float guard = RoundBox(q, new Vector2(0, -0.42f), new Vector2(0.3f, 0.06f), 0.03f);
            float grip = Box(q, new Vector2(0, -0.64f), new Vector2(0.055f, 0.16f));
            float pommel = Circle(q, new Vector2(0, -0.84f), 0.09f);
            return Union(Union(blade, tip, guard), grip, pommel);
        }

        private static float AnvilShape(Vector2 p)
        {
            float top = RoundBox(p, new Vector2(0.08f, 0.26f), new Vector2(0.6f, 0.16f), 0.04f);
            float horn = Triangle(p, new Vector2(-0.52f, 0.42f), new Vector2(-0.52f, 0.12f), new Vector2(-0.95f, 0.36f));
            float waist = Box(p, new Vector2(0.08f, -0.12f), new Vector2(0.24f, 0.24f));
            float foot = RoundBox(p, new Vector2(0.08f, -0.48f), new Vector2(0.5f, 0.14f), 0.04f);
            float spark = Star(p, new Vector2(0.36f, 0.72f), 0.2f, 4, 0.3f);
            return Union(Union(top, horn, waist), foot, spark);
        }

        private static float HeartShape(Vector2 p)
        {
            var q = new Vector2(Mathf.Abs(p.x), p.y + 0.78f) / 1.45f;
            if (q.y + q.x > 1.0f) return ((q - new Vector2(0.25f, 0.75f)).magnitude - Mathf.Sqrt(2f) / 4f) * 1.45f;
            float a = (q - new Vector2(0, 1)).sqrMagnitude;
            float m = Mathf.Max(q.x + q.y, 0) * 0.5f;
            float b = (q - new Vector2(m, m)).sqrMagnitude;
            return Mathf.Sqrt(Mathf.Min(a, b)) * Mathf.Sign(q.x - q.y) * 1.45f;
        }

        private static float MortarShape(Vector2 p)
        {
            float bowl = Intersect(Circle(p, new Vector2(0, -0.05f), 0.66f), p.y + 0.05f);
            bowl = Union(bowl, Box(p, new Vector2(0, -0.02f), new Vector2(0.72f, 0.07f)));
            float foot = RoundBox(p, new Vector2(0, -0.76f), new Vector2(0.34f, 0.1f), 0.04f);
            float pestle = Segment(p, new Vector2(0.05f, 0.05f), new Vector2(0.55f, 0.78f), 0.11f);
            float band = Box(p, new Vector2(0, -0.28f), new Vector2(0.6f, 0.04f));
            return Subtract(Union(bowl, foot, pestle), band);
        }

        private static float TargetShape(Vector2 p)
        {
            float rings = Union(Ring(p, Vector2.zero, 0.78f, 0.08f), Ring(p, Vector2.zero, 0.48f, 0.08f), Circle(p, 0.2f));
            float arrow = Segment(p, new Vector2(0.1f, 0.1f), new Vector2(0.86f, 0.86f), 0.05f);
            float fletch = Triangle(p, new Vector2(0.62f, 0.86f), new Vector2(0.86f, 0.62f), new Vector2(0.96f, 0.96f));
            return Union(rings, arrow, fletch);
        }

        private static float SproutShape(Vector2 p)
        {
            float stem = Segment(p, new Vector2(0, -0.6f), new Vector2(0, 0.25f), 0.07f);
            float leftLeaf = Intersect(Circle(p, new Vector2(-0.1f, -0.25f), 0.5f), Circle(p, new Vector2(-0.48f, 0.35f), 0.5f));
            float rightLeaf = Intersect(Circle(p, new Vector2(0.1f, 0.05f), 0.55f), Circle(p, new Vector2(0.55f, 0.62f), 0.55f));
            float soil = Intersect(Circle(p, new Vector2(0, -1.25f), 0.75f), p.y + 0.95f);
            return Union(Union(stem, leftLeaf, rightLeaf), soil);
        }

        private static float ChestShape(Vector2 p)
        {
            float lid = Intersect(Circle(p, new Vector2(0, -0.1f), 0.8f), Box(p, new Vector2(0, 0.42f), new Vector2(0.78f, 0.3f)));
            float body = RoundBox(p, new Vector2(0, -0.36f), new Vector2(0.78f, 0.38f), 0.06f);
            float seam = Box(p, new Vector2(0, 0.04f), new Vector2(0.8f, 0.04f));
            float plate = RoundBox(p, new Vector2(0, -0.04f), new Vector2(0.14f, 0.18f), 0.04f);
            float keyhole = Union(Circle(p, new Vector2(0, -0.0f), 0.05f), Box(p, new Vector2(0, -0.09f), new Vector2(0.025f, 0.06f)));
            float straps = Union(Box(p, new Vector2(-0.48f, -0.1f), new Vector2(0.05f, 0.62f)), Box(p, new Vector2(0.48f, -0.1f), new Vector2(0.05f, 0.62f)));
            float shape = Subtract(Union(lid, body), Union(seam, straps));
            return Subtract(Union(shape, plate), keyhole);
        }

        private static float CompassShape(Vector2 p)
        {
            float ring = Ring(p, Vector2.zero, 0.8f, 0.07f);
            float needle = Star(p, Vector2.zero, 0.66f, 4, 0.2f);
            float small = Star(Rotate(p, Vector2.zero, 45f), Vector2.zero, 0.42f, 4, 0.25f);
            return Subtract(Union(ring, needle, small), Circle(p, 0.07f));
        }

        private static float BannerShape(Vector2 p)
        {
            float pole = Box(p, new Vector2(0, 0.78f), new Vector2(0.62f, 0.06f));
            float cloth = Box(p, new Vector2(0, 0.05f), new Vector2(0.48f, 0.72f));
            float notch = Triangle(p, new Vector2(-0.5f, -0.8f), new Vector2(0.5f, -0.8f), new Vector2(0, -0.38f));
            float chevron = Union(Segment(p, new Vector2(-0.28f, 0.28f), new Vector2(0, 0.02f), 0.07f), Segment(p, new Vector2(0.28f, 0.28f), new Vector2(0, 0.02f), 0.07f));
            float finials = Union(Circle(p, new Vector2(-0.66f, 0.78f), 0.1f), Circle(p, new Vector2(0.66f, 0.78f), 0.1f));
            return Union(Subtract(Subtract(cloth, notch), chevron), pole, finials);
        }

        private static float SunShape(Vector2 p)
        {
            float disc = Circle(p, 0.42f);
            float rays = float.MaxValue;
            for (int i = 0; i < 8; i++)
            {
                var q = Rotate(p, Vector2.zero, i * 45f);
                rays = Mathf.Min(rays, Segment(q, new Vector2(0, 0.6f), new Vector2(0, 0.86f), 0.07f));
            }

            return Union(disc, rays);
        }

        private static float CrownShape(Vector2 p)
        {
            float band = Box(p, new Vector2(0, -0.48f), new Vector2(0.72f, 0.16f));
            float points = Union(Triangle(p, new Vector2(-0.72f, -0.36f), new Vector2(-0.22f, -0.36f), new Vector2(-0.68f, 0.5f)),
                Triangle(p, new Vector2(-0.3f, -0.36f), new Vector2(0.3f, -0.36f), new Vector2(0, 0.62f)),
                Triangle(p, new Vector2(0.22f, -0.36f), new Vector2(0.72f, -0.36f), new Vector2(0.68f, 0.5f)));
            float gems = Union(Circle(p, new Vector2(-0.68f, 0.56f), 0.1f), Circle(p, new Vector2(0, 0.7f), 0.11f), Circle(p, new Vector2(0.68f, 0.56f), 0.1f));
            float jewel = Diamond(p, new Vector2(0, -0.48f), 0.1f);
            return Subtract(Union(band, points, gems), jewel);
        }

        private static float ChevronsShape(Vector2 p)
        {
            float d = float.MaxValue;
            for (int i = 0; i < 3; i++)
            {
                float y = 0.5f - i * 0.48f;
                d = Mathf.Min(d, Union(Segment(p, new Vector2(-0.6f, y + 0.2f), new Vector2(0, y - 0.2f), 0.11f), Segment(p, new Vector2(0.6f, y + 0.2f), new Vector2(0, y - 0.2f), 0.11f)));
            }

            return d;
        }

        private static float LockShape(Vector2 p)
        {
            float body = RoundBox(p, new Vector2(0, -0.3f), new Vector2(0.56f, 0.46f), 0.08f);
            float arch = Intersect(Ring(p, new Vector2(0, 0.24f), 0.34f, 0.09f), 0.2f - p.y);
            float shackle = Union(arch, Box(p, new Vector2(-0.34f, 0.12f), new Vector2(0.09f, 0.14f)), Box(p, new Vector2(0.34f, 0.12f), new Vector2(0.09f, 0.14f)));
            float keyhole = Union(Circle(p, new Vector2(0, -0.22f), 0.1f), Box(p, new Vector2(0, -0.4f), new Vector2(0.04f, 0.12f)));
            return Subtract(Union(body, shackle), keyhole);
        }

        private static float RerollShape(Vector2 p)
        {
            float ring = Ring(p, Vector2.zero, 0.6f, 0.1f);
            float gapA = Box(Rotate(p, Vector2.zero, 20f), new Vector2(0.6f, 0.0f), new Vector2(0.2f, 0.12f));
            float gapB = Box(Rotate(p, Vector2.zero, 20f), new Vector2(-0.6f, 0.0f), new Vector2(0.2f, 0.12f));
            float arcs = Subtract(ring, Union(gapA, gapB));
            var ra = Rotate(new Vector2(0.6f, 0.12f), Vector2.zero, -20f);
            var rb = Rotate(new Vector2(-0.6f, -0.12f), Vector2.zero, -20f);
            float headA = Triangle(p, ra + new Vector2(-0.26f, 0.02f), ra + new Vector2(0.26f, 0.02f), ra + new Vector2(0f, -0.3f));
            float headB = Triangle(p, rb + new Vector2(-0.26f, -0.02f), rb + new Vector2(0.26f, -0.02f), rb + new Vector2(0f, 0.3f));
            return Union(arcs, headA, headB);
        }

        private static float SpeakerShape(Vector2 p)
        {
            float box = Box(p, new Vector2(-0.52f, 0), new Vector2(0.16f, 0.22f));
            float cone = Triangle(p, new Vector2(-0.42f, 0.2f), new Vector2(-0.42f, -0.2f), new Vector2(0.1f, 0f));
            cone = Union(cone, Intersect(Triangle(p, new Vector2(-0.42f, 0.0f), new Vector2(0.12f, 0.62f), new Vector2(0.12f, -0.62f)), p.x - 0.12f));
            return Union(box, cone);
        }

        private static float MotionShape(Vector2 p)
        {
            float d = float.MaxValue;
            for (int i = 0; i < 3; i++)
            {
                float y = 0.42f - i * 0.42f;
                float wave = Mathf.Abs(p.y - y - Mathf.Sin(p.x * 3.4f + i) * 0.12f) - 0.07f;
                d = Mathf.Min(d, Intersect(wave, Mathf.Abs(p.x) - 0.8f));
            }

            return d;
        }

        private static float GemShape(Vector2 p)
        {
            float gem = Union(Triangle(p, new Vector2(-0.78f, 0.22f), new Vector2(0.78f, 0.22f), new Vector2(0, -0.86f)),
                Intersect(Box(p, new Vector2(0, 0.42f), new Vector2(0.78f, 0.2f)), Triangle(p, new Vector2(-1.3f, 0.22f), new Vector2(1.3f, 0.22f), new Vector2(0, 1.6f))));
            float facets = Union(Segment(p, new Vector2(-0.78f, 0.22f), new Vector2(0.78f, 0.22f), 0.03f), Segment(p, new Vector2(-0.3f, 0.22f), new Vector2(0, -0.8f), 0.03f), Segment(p, new Vector2(0.3f, 0.22f), new Vector2(0, -0.8f), 0.03f));
            return Subtract(gem, facets);
        }

        private static float EscapeShape(Vector2 p)
        {
            float frame = Subtract(Box(p, new Vector2(-0.2f, 0), new Vector2(0.52f, 0.78f)), Box(p, new Vector2(-0.2f, 0), new Vector2(0.4f, 0.66f)));
            frame = Subtract(frame, Box(p, new Vector2(0.32f, 0.1f), new Vector2(0.14f, 0.24f)));
            float arrow = Union(Segment(p, new Vector2(-0.22f, 0.1f), new Vector2(0.78f, 0.1f), 0.08f),
                Union(Segment(p, new Vector2(0.52f, 0.36f), new Vector2(0.8f, 0.1f), 0.08f), Segment(p, new Vector2(0.52f, -0.16f), new Vector2(0.8f, 0.1f), 0.08f)));
            return Union(frame, arrow);
        }

        private static float ShareShape(Vector2 p)
        {
            float tray = Union(Segment(p, new Vector2(-0.6f, -0.04f), new Vector2(-0.6f, -0.74f), 0.085f),
                Union(Segment(p, new Vector2(-0.6f, -0.74f), new Vector2(0.6f, -0.74f), 0.085f), Segment(p, new Vector2(0.6f, -0.74f), new Vector2(0.6f, -0.04f), 0.085f)));
            float arrow = Union(Segment(p, new Vector2(0f, -0.3f), new Vector2(0f, 0.78f), 0.09f),
                Union(Segment(p, new Vector2(-0.34f, 0.44f), new Vector2(0f, 0.8f), 0.09f), Segment(p, new Vector2(0.34f, 0.44f), new Vector2(0f, 0.8f), 0.09f)));
            return Union(tray, arrow);
        }

        private static float SkullShape(Vector2 p)
        {
            float head = Circle(p, new Vector2(0, 0.14f), 0.64f);
            float jaw = RoundBox(p, new Vector2(0, -0.5f), new Vector2(0.36f, 0.24f), 0.06f);
            float skull = Union(head, jaw);
            float eyes = Union(Circle(p, new Vector2(-0.25f, 0.06f), 0.17f), Circle(p, new Vector2(0.25f, 0.06f), 0.17f));
            float nose = Diamond(p, new Vector2(0, -0.2f), 0.08f);
            float teeth = Union(Box(p, new Vector2(-0.12f, -0.56f), new Vector2(0.025f, 0.12f)), Box(p, new Vector2(0.12f, -0.56f), new Vector2(0.025f, 0.12f)));
            return Subtract(skull, Union(eyes, nose, teeth));
        }

        /// <summary>
        /// The gatekeeper's head and shoulders in a round frame: a block of a
        /// skull under a stepped crown with two finials, wing slabs behind the
        /// shoulder stones. The eye slots under his sloping brows and the
        /// lantern slot of his mouth are holes, so whatever is drawn under the
        /// icon shows through them.
        /// </summary>
        private static float GatekeeperShape(Vector2 p)
        {
            // He is the same on both sides.
            var m = new Vector2(Mathf.Abs(p.x), p.y);
            float shoulders = RoundBox(m, new Vector2(0, -0.86f), new Vector2(0.8f, 0.3f), 0.05f);
            float stones = RoundBox(m, new Vector2(0.5f, -0.56f), new Vector2(0.27f, 0.1f), 0.03f);
            float collar = Box(m, new Vector2(0, -0.5f), new Vector2(0.24f, 0.14f));
            float skull = RoundBox(m, new Vector2(0, -0.04f), new Vector2(0.37f, 0.33f), 0.04f);
            float crown = Union(Box(m, new Vector2(0, 0.34f), new Vector2(0.31f, 0.06f)), Box(m, new Vector2(0, 0.45f), new Vector2(0.22f, 0.06f)), Box(m, new Vector2(0.15f, 0.55f), new Vector2(0.03f, 0.05f)));
            float wings = Union(Segment(m, new Vector2(0.52f, -0.5f), new Vector2(0.84f, 0.3f), 0.085f), Segment(m, new Vector2(0.6f, -0.5f), new Vector2(0.97f, 0f), 0.085f));
            float body = Union(Union(shoulders, stones, collar), Union(skull, crown, wings));
            float eye = Segment(m, new Vector2(0.09f, 0.02f), new Vector2(0.27f, 0.1f), 0.045f);
            float mouth = RoundBox(m, new Vector2(0, -0.24f), new Vector2(0.1f, 0.04f), 0.02f);
            return Intersect(Subtract(body, Union(eye, mouth)), Circle(p, 0.9f));
        }

        /// <summary>The Blight sigil: a ring around a five-point star stood on its head.</summary>
        private static float BlightShape(Vector2 p)
        {
            float ring = Ring(p, Vector2.zero, 0.84f, 0.07f);
            float star = Stroke(Star(p, new Vector2(0, 0.02f), 0.72f, 5, 0.3f, -90f), 0.06f);
            return Union(ring, star, Circle(p, new Vector2(0, 0.02f), 0.1f));
        }

        private static float HourglassShape(Vector2 p)
        {
            float top = Triangle(p, new Vector2(-0.5f, 0.66f), new Vector2(0.5f, 0.66f), new Vector2(0, 0.02f));
            float bottom = Triangle(p, new Vector2(-0.5f, -0.66f), new Vector2(0.5f, -0.66f), new Vector2(0, -0.02f));
            float glass = Union(Stroke(top, 0.06f), Stroke(bottom, 0.06f));
            float sand = Intersect(bottom, p.y + 0.3f);
            float caps = Union(RoundBox(p, new Vector2(0, 0.76f), new Vector2(0.62f, 0.08f), 0.03f), RoundBox(p, new Vector2(0, -0.76f), new Vector2(0.62f, 0.08f), 0.03f));
            return Union(glass, sand, caps);
        }

        private static float FangShape(Vector2 p)
        {
            float left = Triangle(p, new Vector2(-0.62f, 0.62f), new Vector2(-0.1f, 0.62f), new Vector2(-0.3f, -0.72f));
            float right = Triangle(p, new Vector2(0.1f, 0.62f), new Vector2(0.62f, 0.62f), new Vector2(0.3f, -0.4f));
            float gum = RoundBox(p, new Vector2(0, 0.72f), new Vector2(0.78f, 0.12f), 0.06f);
            return Union(left, right, gum);
        }

        private static float CandleShape(Vector2 p)
        {
            float body = RoundBox(p, new Vector2(0, -0.32f), new Vector2(0.24f, 0.46f), 0.04f);
            float drip = Circle(p, new Vector2(0.14f, 0.08f), 0.1f);
            float flame = Intersect(Circle(p, new Vector2(-0.12f, 0.46f), 0.26f), Circle(p, new Vector2(0.12f, 0.46f), 0.26f));
            flame = Union(flame, Triangle(p, new Vector2(-0.14f, 0.5f), new Vector2(0.14f, 0.5f), new Vector2(0, 0.92f)));
            float dish = RoundBox(p, new Vector2(0, -0.8f), new Vector2(0.5f, 0.07f), 0.03f);
            return Union(Union(body, drip, flame), dish);
        }

        /// <summary>Two notes on one slanted beam: tilted note heads, upright stems.</summary>
        private static float BulwarkShape(Vector2 p)
        {
            float shield = ShieldShape(p, false);
            // The outline all round, the lower half solid: half the blow gets through.
            return Union(Stroke(shield, 0.07f), Intersect(shield, p.y - 0.1f));
        }

        private static float RiposteShape(Vector2 p)
        {
            float rapier = RapierShape(p * 1.15f) / 1.15f;
            // A quarter arc over the upper left, its arrowhead turning the blow back down.
            float arc = Intersect(Ring(p, new Vector2(0.05f, 0.05f), 0.78f, 0.07f), Intersect(p.x - 0.05f, 0.05f - p.y));
            float head = Triangle(p, new Vector2(-0.9f, 0.1f), new Vector2(-0.56f, 0.1f), new Vector2(-0.73f, -0.2f));
            return Union(rapier, arc, head);
        }

        private static float QuakeShape(Vector2 p)
        {
            float ground = RoundBox(p, new Vector2(0, -0.72f), new Vector2(0.86f, 0.14f), 0.05f);
            float crack = Union(Segment(p, new Vector2(-0.1f, 0.84f), new Vector2(0.16f, 0.36f), 0.09f),
                Segment(p, new Vector2(0.16f, 0.36f), new Vector2(-0.18f, -0.06f), 0.09f),
                Segment(p, new Vector2(-0.18f, -0.06f), new Vector2(0.06f, -0.6f), 0.09f));
            float shards = Union(Diamond(p, new Vector2(-0.6f, -0.3f), 0.16f), Diamond(p, new Vector2(0.62f, -0.26f), 0.13f));
            return Union(Subtract(ground, Box(p, new Vector2(0.04f, -0.72f), new Vector2(0.07f, 0.2f))), crack, shards);
        }

        private static float TransmuteShape(Vector2 p)
        {
            float left = FlaskShape((p - new Vector2(-0.42f, -0.1f)) / 0.58f) * 0.58f;
            float right = FlaskShape((p - new Vector2(0.42f, -0.1f)) / 0.58f) * 0.58f;
            float spark = Star(p, new Vector2(0, 0.68f), 0.24f, 4, 0.35f);
            return Union(left, right, spark);
        }

        private static float LegacyShape(Vector2 p)
        {
            float stone = RoundBox(p, new Vector2(0, -0.74f), new Vector2(0.62f, 0.12f), 0.05f);
            float trunk = Segment(p, new Vector2(0, -0.62f), new Vector2(0, 0.1f), 0.09f);
            float branches = Union(Segment(p, new Vector2(0, 0.0f), new Vector2(-0.46f, 0.42f), 0.07f),
                Segment(p, new Vector2(0, 0.0f), new Vector2(0.46f, 0.42f), 0.07f),
                Segment(p, new Vector2(0, 0.1f), new Vector2(0, 0.62f), 0.07f));
            float crown = Union(Circle(p, new Vector2(-0.5f, 0.5f), 0.2f), Circle(p, new Vector2(0.5f, 0.5f), 0.2f), Circle(p, new Vector2(0, 0.72f), 0.22f));
            float roots = Union(Segment(p, new Vector2(0, -0.6f), new Vector2(-0.3f, -0.62f), 0.05f), Segment(p, new Vector2(0, -0.6f), new Vector2(0.3f, -0.62f), 0.05f));
            return Union(Union(stone, trunk, branches), crown, roots);
        }

        private static float SecondWindShape(Vector2 p)
        {
            float heart = HeartShape((p - new Vector2(0.1f, -0.1f)) / 0.62f) * 0.62f;
            float gust = Intersect(Ring(p, new Vector2(0.05f, -0.05f), 0.76f, 0.06f), Intersect(-p.x - 0.0f, 0.5f - p.y));
            float upper = Intersect(Ring(p, new Vector2(-0.2f, 0.55f), 0.3f, 0.06f), p.x + 0.2f);
            float tail = Segment(p, new Vector2(-0.2f, 0.85f), new Vector2(0.55f, 0.85f), 0.06f);
            return Union(heart, Union(gust, upper, tail));
        }

        private static float SpoilsShape(Vector2 p)
        {
            float crown = CrownShape((p - new Vector2(0, 0.42f)) / 0.62f) * 0.62f;
            float blade = Segment(p, new Vector2(0, -0.86f), new Vector2(0, 0.0f), 0.08f);
            float guard = Segment(p, new Vector2(-0.34f, -0.5f), new Vector2(0.34f, -0.5f), 0.07f);
            float pommel = Circle(p, new Vector2(0, -0.9f), 0.09f);
            return Union(crown, Union(blade, guard, pommel));
        }

        private static float LullabyShape(Vector2 p)
        {
            float moon = Subtract(Circle(p, new Vector2(-0.12f, -0.02f), 0.72f), Circle(p, new Vector2(0.2f, 0.2f), 0.6f));
            float star = Star(p, new Vector2(0.5f, -0.4f), 0.24f, 4, 0.38f);
            float small = Star(p, new Vector2(0.62f, 0.5f), 0.14f, 4, 0.38f);
            return Union(moon, star, small);
        }

        private static float ControllerShape(Vector2 p)
        {
            var side = new Vector2(Mathf.Abs(p.x), p.y);
            float body = RoundBox(p, new Vector2(0f, 0.12f), new Vector2(0.66f, 0.3f), 0.26f);
            float grip = Segment(side, new Vector2(0.56f, 0f), new Vector2(0.68f, -0.4f), 0.2f);
            var cross = p - new Vector2(-0.36f, 0.14f);
            float dpad = Union(Box(cross, Vector2.zero, new Vector2(0.17f, 0.055f)), Box(cross, Vector2.zero, new Vector2(0.055f, 0.17f)));
            float buttons = Union(Circle(p, new Vector2(0.28f, 0.06f), 0.075f), Circle(p, new Vector2(0.46f, 0.22f), 0.075f));
            return Subtract(Union(body, grip), Union(dpad, buttons));
        }

        private static float MusicShape(Vector2 p)
        {
            float left = Ellipse(p - new Vector2(-0.46f, -0.56f), 0.27f, 0.2f, -0.35f);
            float right = Ellipse(p - new Vector2(0.4f, -0.42f), 0.27f, 0.2f, -0.35f);
            float stems = Union(Segment(p, new Vector2(-0.22f, -0.52f), new Vector2(-0.22f, 0.6f), 0.07f), Segment(p, new Vector2(0.64f, -0.38f), new Vector2(0.64f, 0.78f), 0.07f));
            float beam = Segment(p, new Vector2(-0.22f, 0.6f), new Vector2(0.64f, 0.78f), 0.13f);
            return Union(Union(left, right), Union(stems, beam));
        }

        /// <summary>An ellipse of radii <paramref name="a"/> and <paramref name="b"/> turned by <paramref name="turn"/> radians (an estimate that is good enough for drawing).</summary>
        private static float Ellipse(Vector2 q, float a, float b, float turn)
        {
            float c = Mathf.Cos(turn), s = Mathf.Sin(turn);
            var r = new Vector2(c * q.x + s * q.y, -s * q.x + c * q.y);
            float k = new Vector2(r.x / a, r.y / b).magnitude;
            return (k - 1f) * Mathf.Min(a, b);
        }

        // ---------- The live side ----------

        /// <summary>The Hearth's flame: a teardrop with a cut-out inner tongue.</summary>
        private static float FlameShape(Vector2 p)
        {
            float body = Union(Circle(p, new Vector2(0, -0.3f), 0.52f), Triangle(p, new Vector2(-0.5f, -0.12f), new Vector2(0.5f, -0.12f), new Vector2(0.08f, 0.94f)));
            float tongue = Union(Circle(p, new Vector2(0, -0.42f), 0.24f), Triangle(p, new Vector2(-0.22f, -0.36f), new Vector2(0.22f, -0.36f), new Vector2(-0.04f, 0.16f)));
            return Subtract(body, tongue);
        }

        /// <summary>A deed: an unrolled scroll with two lines of writing.</summary>
        private static float ScrollShape(Vector2 p)
        {
            float sheet = RoundBox(p, Vector2.zero, new Vector2(0.5f, 0.62f), 0.06f);
            float rolls = Union(RoundBox(p, new Vector2(0, 0.66f), new Vector2(0.66f, 0.12f), 0.12f), RoundBox(p, new Vector2(0, -0.66f), new Vector2(0.66f, 0.12f), 0.12f));
            float lines = Union(Box(p, new Vector2(0, 0.18f), new Vector2(0.32f, 0.05f)), Box(p, new Vector2(-0.06f, -0.08f), new Vector2(0.26f, 0.05f)), Box(p, new Vector2(0.04f, -0.32f), new Vector2(0.28f, 0.05f)));
            return Union(Subtract(sheet, lines), rolls);
        }

        /// <summary>House Rank: two laurel branches around a star.</summary>
        private static float LaurelShape(Vector2 p)
        {
            var q = new Vector2(Mathf.Abs(p.x), p.y);
            float stem = Intersect(Ring(q, new Vector2(-0.1f, 0.05f), 0.76f, 0.05f), -q.y + 0.6f);
            float leaves = 1f;
            for (int i = 0; i < 4; i++)
            {
                float a = (-70f + i * 38f) * Mathf.Deg2Rad;
                var c = new Vector2(-0.1f, 0.05f) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.76f;
                leaves = Union(leaves, Circle(q, c + new Vector2(0.08f, 0.02f), 0.13f));
            }

            float branch = Intersect(Union(stem, leaves), 0.2f - q.x);
            return Union(branch, Star(p, new Vector2(0, 0.02f), 0.34f, 5, 0.45f));
        }

        /// <summary>A Sigil: a round seal with a pointed star stamped in it.</summary>
        private static float SigilShape(Vector2 p)
        {
            float seal = Circle(p, 0.86f);
            float rim = Stroke(Circle(p, 0.7f), 0.045f);
            float mark = Star(p, Vector2.zero, 0.52f, 4, 0.3f, 45f);
            return Subtract(seal, Union(rim, mark));
        }

        /// <summary>A cloak on its shoulders: a flared bell with a collar.</summary>
        private static float CloakShape(Vector2 p)
        {
            float bell = Intersect(Triangle(p, new Vector2(-0.82f, -0.86f), new Vector2(0.82f, -0.86f), new Vector2(0, 0.86f)), p.y - 0.52f);
            float shoulders = Circle(p, new Vector2(0, 0.38f), 0.42f);
            float body = Union(bell, shoulders);
            float collar = Circle(p, new Vector2(0, 0.62f), 0.17f);
            float split = Box(p, new Vector2(0, -0.5f), new Vector2(0.045f, 0.4f));
            return Subtract(body, Union(collar, split));
        }

        /// <summary>A dash trail: three streaks of falling length.</summary>
        private static float TrailShape(Vector2 p)
        {
            return Union(Segment(p, new Vector2(-0.7f, 0.42f), new Vector2(0.62f, 0.42f), 0.11f),
                Segment(p, new Vector2(-0.4f, 0f), new Vector2(0.62f, 0f), 0.11f),
                Segment(p, new Vector2(-0.1f, -0.42f), new Vector2(0.62f, -0.42f), 0.11f));
        }

        /// <summary>The rule of the day: two curved arrows chasing each other.</summary>
        private static float TwistShape(Vector2 p)
        {
            float arcs = Union(Intersect(Ring(p, Vector2.zero, 0.6f, 0.11f), p.y - 0.1f), Intersect(Ring(p, Vector2.zero, 0.6f, 0.11f), -p.y - 0.1f));
            arcs = Intersect(arcs, Mathf.Max(-p.x - 0.62f, p.x - 0.72f));
            float heads = Union(Triangle(p, new Vector2(0.38f, 0.08f), new Vector2(0.86f, 0.08f), new Vector2(0.62f, -0.3f)), Triangle(p, new Vector2(-0.38f, -0.08f), new Vector2(-0.86f, -0.08f), new Vector2(-0.62f, 0.3f)));
            return Union(Subtract(arcs, Box(p, new Vector2(0.62f, 0.05f), new Vector2(0.2f, 0.12f))), heads);
        }

        /// <summary>A board: a three-step podium.</summary>
        private static float PodiumShape(Vector2 p)
        {
            float steps = Union(Box(p, new Vector2(0, -0.2f), new Vector2(0.26f, 0.56f)), Box(p, new Vector2(-0.56f, -0.42f), new Vector2(0.28f, 0.34f)), Box(p, new Vector2(0.56f, -0.52f), new Vector2(0.28f, 0.24f)));
            float star = Star(p, new Vector2(0, 0.06f), 0.18f, 5, 0.45f);
            return Subtract(steps, star);
        }
    }
}
