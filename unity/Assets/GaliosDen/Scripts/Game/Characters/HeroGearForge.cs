using System.Collections.Generic;
using GaliosDen.Core.Gear;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// The pen gear is drawn with. It records shapes into a <see cref="HeroKit"/>
    /// through a mount (an origin, a turn and a scale), dulls every colour
    /// and puts out every glow for a broken item, and keeps what the wearer
    /// needs afterwards: where the item's middle is, where a weapon's tip and
    /// middle are, and where a Legendary may glint.
    /// </summary>
    internal sealed class GearBuild
    {
        public struct Point
        {
            public Transform Pivot;
            public Vector3 At;
            public float Spread;
        }

        private static readonly Color CrackColor = Palette.Hex(0x17121A);

        public readonly HeroKit Kit = new HeroKit();
        public readonly HeroFit Fit;
        public readonly List<Point> Glints = new List<Point>();

        public GearLook Look;

        /// <summary>The rarity's colour and glow, for the trim of the item being drawn.</summary>
        public Color Trim;
        public float Glow;

        public Transform CentrePivot;
        public Vector3 Centre;
        public bool HasWeapon;
        public Vector3 Tip;
        public Vector3 Spark;
        public int Signature;

        private Vector3 _origin;
        private Quaternion _turn = Quaternion.identity;
        private bool _turned;
        private float _scale = 1f;
        private int _first;

        public GearBuild(HeroFit fit)
        {
            Fit = fit;
        }

        /// <summary>Shapes drawn since <see cref="Begin"/>.</summary>
        public int Shapes => Kit.ShapeCount - _first;

        public void Begin(GearLook look)
        {
            Look = look;
            Trim = look.Trim;
            Glow = look.Glow;
            CentrePivot = null;
            Centre = Vector3.zero;
            Keep = false;
            Glints.Clear();
            Signature = 17;
            _first = Kit.ShapeCount;
            Mount(Vector3.zero);
        }

        /// <summary>Every shape from here on is placed from <paramref name="origin"/>, turned and scaled.</summary>
        public void Mount(Vector3 origin, Vector3 euler = default, float scale = 1f)
        {
            _origin = origin;
            _turned = euler != Vector3.zero;
            _turn = _turned ? Quaternion.Euler(euler) : Quaternion.identity;
            _scale = scale;
        }

        /// <summary>A point of the current mount in the pivot's space.</summary>
        public Vector3 P(Vector3 at) => _origin + (_turned ? _turn * (at * _scale) : at * _scale);

        public Vector3 P(float x, float y, float z) => P(new Vector3(x, y, z));

        private Vector3 E(Vector3 euler) => _turned ? (_turn * Quaternion.Euler(euler)).eulerAngles : euler;

        /// <summary>The Euler angles that point a shape's +Z along <paramref name="forward"/> with its +Y toward <paramref name="up"/>.</summary>
        public static Vector3 Face(Vector3 forward, Vector3 up) => Quaternion.LookRotation(forward, up).eulerAngles;

        /// <summary>Set while drawing the wearer's own skin or hair, which a broken item does not dull.</summary>
        public bool Keep;

        /// <summary>A broken item is grey and dark; a whole one keeps its colours.</summary>
        public Color Tint(Color c)
        {
            if (!Look.Broken || Keep) return c;
            float grey = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
            return new Color(Mathf.Lerp(c.r, grey, 0.72f) * 0.6f, Mathf.Lerp(c.g, grey, 0.72f) * 0.6f, Mathf.Lerp(c.b, grey, 0.72f) * 0.62f, 1f);
        }

        private float Lit(float emission) => Look.Broken ? 0f : emission;

        private void Note(Vector3 at, Vector3 size, Color c)
        {
            unchecked
            {
                int h = Signature;
                h = h * 31 + Mathf.RoundToInt(at.x * 1000f);
                h = h * 31 + Mathf.RoundToInt(at.y * 1000f);
                h = h * 31 + Mathf.RoundToInt(at.z * 1000f);
                h = h * 31 + Mathf.RoundToInt(size.x * 1000f) + Mathf.RoundToInt(size.y * 1000f) * 7 + Mathf.RoundToInt(size.z * 1000f) * 13;
                h = h * 31 + Mathf.RoundToInt(c.r * 255f) + Mathf.RoundToInt(c.g * 255f) * 256 + Mathf.RoundToInt(c.b * 255f) * 65536;
                Signature = h;
            }
        }

        public void Box(Transform p, Vector3 at, Vector3 size, Color c, Vector3 euler = default, float emission = 0f)
        {
            c = Tint(c);
            Note(at, size, c);
            Kit.Box(p, P(at), size * _scale, c, E(euler), Lit(emission));
        }

        public void Ball(Transform p, Vector3 at, Vector3 size, Color c, Vector3 euler = default, float emission = 0f)
        {
            c = Tint(c);
            Note(at, size, c);
            Kit.Ball(p, P(at), size * _scale, c, E(euler), Lit(emission));
        }

        public void Pill(Transform p, Vector3 at, Vector3 size, Color c, Vector3 euler = default, float emission = 0f)
        {
            c = Tint(c);
            Note(at, size, c);
            Kit.Pill(p, P(at), size * _scale, c, E(euler), Lit(emission));
        }

        public void Can(Transform p, Vector3 at, Vector3 size, Color c, Vector3 euler = default, float emission = 0f)
        {
            c = Tint(c);
            Note(at, size, c);
            Kit.Can(p, P(at), size * _scale, c, E(euler), Lit(emission));
        }

        public void Cone(Transform p, Vector3 at, Vector3 size, Color c, Vector3 euler = default, float emission = 0f)
        {
            c = Tint(c);
            Note(at, size, c);
            Kit.Cone(p, P(at), size * _scale, c, E(euler), Lit(emission));
        }

        public void Ring(Transform p, Vector3 at, Vector3 size, Color c, Vector3 euler = default, float emission = 0f)
        {
            c = Tint(c);
            Note(at, size, c);
            Kit.Ring(p, P(at), size * _scale, c, E(euler), Lit(emission));
        }

        /// <summary>A slab or lathe from <see cref="ShapeMeshes"/>; it must be the same on both sides of its YZ plane.</summary>
        public void Shape(Transform p, Mesh mesh, Vector3 at, Vector3 size, Color c, Vector3 euler = default, float emission = 0f)
        {
            c = Tint(c);
            Note(at, size, c);
            Kit.Custom(p, mesh, P(at), size * _scale, c, E(euler), Lit(emission));
        }

        /// <summary>A straight bar from one point to another, <paramref name="thickness"/> across and deep.</summary>
        public void Rod(Transform p, Vector3 from, Vector3 to, Vector2 thickness, Color c, float emission = 0f)
        {
            var along = to - from;
            float length = along.magnitude;
            if (length < 0.0001f) return;
            var up = Mathf.Abs(Vector3.Dot(along / length, Vector3.up)) > 0.95f ? Vector3.forward : Vector3.up;
            Box(p, (from + to) * 0.5f, new Vector3(thickness.x, thickness.y, length * 1.08f), c, Face(along, up), emission);
        }

        /// <summary>
        /// Short boxes along an elliptical arc in the mount's XY plane turned
        /// by <paramref name="euler"/>, like <see cref="HeroKit.Arc"/> but able
        /// to glow: rims, crests and straps. Degrees run from +X toward +Y.
        /// </summary>
        public void Arc(Transform p, Vector3 centre, Vector2 radius, float fromDeg, float toDeg, int segments, Vector2 thickness, Color c,
            Vector3 euler = default, float emission = 0f)
        {
            var turn = Quaternion.Euler(euler);
            float step = (toDeg - fromDeg) / segments;
            for (int i = 0; i < segments; i++)
            {
                float a0 = (fromDeg + step * i) * Mathf.Deg2Rad;
                float a1 = (fromDeg + step * (i + 1)) * Mathf.Deg2Rad;
                var p0 = new Vector3(Mathf.Cos(a0) * radius.x, Mathf.Sin(a0) * radius.y, 0);
                var p1 = new Vector3(Mathf.Cos(a1) * radius.x, Mathf.Sin(a1) * radius.y, 0);
                var along = p1 - p0;
                float angle = Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg;
                Box(p, centre + turn * ((p0 + p1) * 0.5f), new Vector3(along.magnitude * 1.14f, thickness.x, thickness.y), c,
                    (turn * Quaternion.Euler(0, 0, angle)).eulerAngles, emission);
            }
        }

        /// <summary>
        /// A crack on a broken item: three dark strokes in a zigzag, lying in
        /// the plane <paramref name="euler"/> turns the XY plane to.
        /// </summary>
        public void Crack(Transform p, Vector3 at, float length, Vector3 euler = default)
        {
            if (!Look.Broken) return;
            var turn = Quaternion.Euler(euler);
            float third = length / 3f;
            for (int i = 0; i < 3; i++)
            {
                float tilt = i == 1 ? -48f : 38f;
                var offset = new Vector3((i - 1) * third * 0.72f, (i == 1 ? 0f : (i == 0 ? 1f : -1f)) * third * 0.2f, 0f);
                Note(at, offset, CrackColor);
                Kit.Box(p, P(at + turn * offset), new Vector3(third * 1.25f, third * 0.22f, third * 0.3f) * _scale, CrackColor,
                    E((turn * Quaternion.Euler(0, 0, tilt)).eulerAngles));
            }
        }

        /// <summary>Where a Legendary may glint: a point of the current mount and how far around it.</summary>
        public void Glint(Transform p, Vector3 at, float spread)
        {
            if (!Look.Shimmers) return;
            Glints.Add(new Point { Pivot = p, At = P(at), Spread = spread * _scale });
        }

        /// <summary>The middle of the item, for the marker the wearer leaves there.</summary>
        public void Middle(Transform p, Vector3 at)
        {
            CentrePivot = p;
            Centre = P(at);
        }
    }

    /// <summary>
    /// Draws every piece of gear from shapes: six weapons, five armors, four
    /// helms, five pairs of boots, eight charms and the ring, each by the
    /// model key its base names. The same drawing serves the worn hero and the
    /// loose item on the floor. Rarity shows as trim in the rarity's colour
    /// that glows more the rarer the item is; a broken item is dull, cracked
    /// and, for a blade, snapped short.
    /// </summary>
    internal static partial class HeroGearForge
    {
        private static readonly Vector3 AlongZ = new Vector3(90, 0, 0);

        /// <summary>The metals of all three materials; hide, cloth and wood stay matt.</summary>
        static HeroGearForge()
        {
            HeroKit.Shine(1f, Metal);
            HeroKit.Shine(1f, MetalDark);
            HeroKit.Shine(1f, MetalLight);
            HeroKit.Shine(0.8f, Fitting);
            HeroKit.Shine(0.8f, MailRing);
            HeroKit.Shine(0.8f, MailLight);
            HeroKit.Shine(0.7f, ScaleA);
            HeroKit.Shine(0.7f, ScaleB);
            HeroKit.Shine(0.8f, CrownBand);
            HeroKit.Shine(0.8f, CrownPoint);
            HeroKit.Shine(0.8f, RingBand);
            HeroKit.Shine(1f, Flat);
            HeroKit.Shine(1f, Ground);
            HeroKit.Shine(1f, Under);
        }

        // Three tones per material; a base's id picks one.
        // Steel, crypt iron and pale brass: all bright enough that metal never reads as leather.
        private static readonly Color[] Metal = { Palette.Hex(0xD3D8E4), Palette.Hex(0xA3ABC0), Palette.Hex(0xDDD0AC) };
        private static readonly Color[] MetalDark = { Palette.Hex(0x8A93A6), Palette.Hex(0x646C82), Palette.Hex(0x9C8C64) };
        private static readonly Color[] MetalLight = { Palette.Hex(0xF2F5FA), Palette.Hex(0xC8CFDE), Palette.Hex(0xF4EBD0) };
        private static readonly Color[] Fitting = { Palette.Hex(0xEDAF44), Palette.Hex(0x6E7488), Palette.Hex(0xB57E26) };
        private static readonly Color[] Hide = { Palette.Hex(0x9A6840), Palette.Hex(0x7F7A52), Palette.Hex(0x5C4438) };
        private static readonly Color[] HideDark = { Palette.Hex(0x66422A), Palette.Hex(0x55522F), Palette.Hex(0x3A2A24) };
        private static readonly Color[] HideLight = { Palette.Hex(0xB98556), Palette.Hex(0x9C976A), Palette.Hex(0x7A5E4C) };
        private static readonly Color[] Cloth = { Palette.Hex(0x4A3C8C), Palette.Hex(0x6E6A86), Palette.Hex(0x7A3354) };
        private static readonly Color[] ClothDark = { Palette.Hex(0x2E255C), Palette.Hex(0x4A475E), Palette.Hex(0x4E1F36) };
        private static readonly Color[] ClothLight = { Palette.Hex(0x6A5BB5), Palette.Hex(0x9390A8), Palette.Hex(0xA04C74) };

        private static readonly Color Wood = Palette.Hex(0x8A5A36);
        private static readonly Color WoodDark = Palette.Hex(0x5E3B24);
        private static readonly Color Cord = Palette.Hex(0x3A2A22);
        private static readonly Color Ivory = Palette.Hex(0xF1E9D2);
        private static readonly Color Bone = Palette.Hex(0xDDD3B4);
        private static readonly Color BoneDark = Palette.Hex(0xA89A6E);
        private static readonly Color Gold = Palette.Hex(0xEDAF44);
        private static readonly Color GoldDark = Palette.Hex(0xB57E26);
        private static readonly Color Linen = Palette.Hex(0xD8CDB4);
        private static readonly Color LinenDark = Palette.Hex(0xA99B7C);

        /// <summary>True for the helms that cover the skull; a crown leaves the hair and the knight's helmet in place.</summary>
        public static bool Covers(string helmKey) => helmKey != "crown";

        /// <summary>Draws <see cref="GearBuild.Look"/> on <see cref="GearBuild.Fit"/>.</summary>
        public static void Build(GearBuild b)
        {
            switch (b.Look.Slot)
            {
                case GearSlot.Weapon: Weapon(b); break;
                case GearSlot.Armor: Armor(b); break;
                case GearSlot.Helm: Helm(b); break;
                case GearSlot.Boots: Boots(b); break;
                case GearSlot.Charm: Charm(b); break;
                case GearSlot.Ring: Ring(b); break;
            }

            b.Mount(Vector3.zero);
        }

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        private static Vector3 V(float size) => new Vector3(size, size, size);
    }
}
