using System;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// How genes show on the body. Every gene is one row in a table: the
    /// slot its look wants, a fallback slot, a priority and a builder. The
    /// class's own gear fills some slots first (a helmet takes the head top,
    /// a still takes the back). Genes are then placed highest priority first;
    /// a gene that finds both its slots taken shrinks to a small badge pinned
    /// on the back of the belt, where the fight camera still sees it. Tints
    /// (skin, eyes) live in <see cref="HeroLooks"/>, body changes in the
    /// skeleton, animated quirks in <see cref="HeroActions"/>, and effects
    /// that fade or float (ghost, steam, lantern glow, afterimage, aura) in
    /// <see cref="Extras"/>. A new gene needs a row here; with no row it is
    /// simply view-only, like Colorblind.
    /// </summary>
    public sealed partial class HeroModelFactory
    {
        /// <summary>Places on the body a look can take. One look per slot.</summary>
        private enum Slot
        {
            None,
            HeadTop,
            HeadSide,
            Above,
            Forehead,
            Eyes,
            Face,
            Ears,
            Neck,
            Chest,
            BeltLeft,
            BeltRight,
            BeltBack,
            Back,
            Cape,
            Shoulder,
            ShoulderPads,
            Arm,
            Hands,
            Feet,
            Markings,
            Badge,
        }

        /// <summary>Where a builder puts its shapes: a pivot, an origin and a turn, so one builder fits any slot.</summary>
        private struct Mount
        {
            public Slot Slot;
            public Transform Parent;
            public Vector3 Origin;
            public Quaternion Turn;
            public float Scale;

            /// <summary>+1 on the weapon side, -1 on the off side.</summary>
            public int Side;
        }

        private sealed class GeneLook
        {
            public GeneId Gene;
            public Slot Primary;
            public Slot Fallback;
            public int Priority;
            public Color Badge;
            public Action<Frame, Mount> Build;
        }

        // Accessory colours.
        private static readonly Color Iron = Palette.Hex(0x5D6470);
        private static readonly Color IronLight = Palette.Hex(0x8A93A6);
        private static readonly Color Stone = Palette.Hex(0x8E8B9A);
        private static readonly Color StoneLight = Palette.Hex(0xB9B6C6);
        private static readonly Color Ember = Palette.Hex(0xFF8A2A);
        private static readonly Color Curse = Palette.Hex(0x6B2F8F);
        private static readonly Color Leaf = Palette.Hex(0x58C24A);
        private static readonly Color LeafDark = Palette.Hex(0x2E8A3A);
        private static readonly Color Wool = Palette.Hex(0xF2F0EA);
        private static readonly Color Crystal = Palette.Hex(0xBDEBFF);
        private static readonly Color Fur = Palette.Hex(0xE0843A);
        private static readonly Color FurLight = Palette.Hex(0xF6E6CC);
        private static readonly Color Ink = Palette.Hex(0x221A22);
        private static readonly Color Burlap = Palette.Hex(0xC9A66B);
        private static readonly Color Lamp = Palette.Hex(0xFFC870);

        private static readonly GeneLook[] Table = BuildTable();

        private static GeneLook[] BuildTable()
        {
            var t = new GeneLook[Enum.GetValues(typeof(GeneId)).Length];
            void Row(GeneId gene, Slot primary, Slot fallback, int priority, int badge, Action<Frame, Mount> build) =>
                t[(int)gene] = new GeneLook
                {
                    Gene = gene, Primary = primary, Fallback = fallback, Priority = priority, Badge = Palette.Hex(badge), Build = build,
                };

            // Gifts.
            Row(GeneId.EagleEye, Slot.HeadSide, Slot.None, 3, 0xC98A3A, HawkFeather);
            Row(GeneId.Lucky, Slot.BeltRight, Slot.BeltLeft, 2, 0x58C24A, Clover);
            Row(GeneId.Stonehide, Slot.None, Slot.None, 0, 0x8E8B9A, StonePatches);
            Row(GeneId.SilverTongue, Slot.Neck, Slot.Ears, 3, 0xD9DEE8, Ruff);
            Row(GeneId.Lightfoot, Slot.Feet, Slot.None, 4, 0x9AD8FF, AnkleWings);
            Row(GeneId.Bookworm, Slot.BeltLeft, Slot.BeltBack, 3, 0x8E3424, Book);
            Row(GeneId.PerfectPitch, Slot.Ears, Slot.None, 2, 0xFFD23F, BellEarring);
            Row(GeneId.BeastFriend, Slot.Shoulder, Slot.None, 9, 0xE0843A, Pet);
            Row(GeneId.EmberBlood, Slot.Markings, Slot.None, 6, 0xFF8A2A, EmberVeins);
            Row(GeneId.Prodigy, Slot.Above, Slot.Chest, 5, 0xFFD23F, Star);
            Row(GeneId.SteadyHands, Slot.Hands, Slot.None, 2, 0x7A5034, Cuffs);
            Row(GeneId.Stubborn, Slot.Forehead, Slot.Arm, 4, 0xE2405A, Headband);

            // Burdens.
            Row(GeneId.ToneDeaf, Slot.Ears, Slot.None, 3, 0xF2D7E6, Earmuffs);
            Row(GeneId.NightBlind, Slot.BeltLeft, Slot.BeltRight, 7, 0xFFC870, Lantern);
            Row(GeneId.Butterfingers, Slot.Hands, Slot.None, 5, 0xEFE8D8, null);
            Row(GeneId.Nearsighted, Slot.Eyes, Slot.None, 4, 0x2A2329, Glasses);
            Row(GeneId.Clumsy, Slot.Face, Slot.Forehead, 2, 0xF2D3A8, Plaster);
            Row(GeneId.Daydreamer, Slot.Above, Slot.HeadSide, 3, 0xF2F0EA, Cloud);
            Row(GeneId.CursedBlood, Slot.Markings, Slot.None, 5, 0x6B2F8F, CursedVeins);

            // Quirks.
            Row(GeneId.GlassCannon, Slot.ShoulderPads, Slot.Back, 6, 0xBDEBFF, Crystals);
            Row(GeneId.Sleepy, Slot.HeadTop, Slot.BeltBack, 3, 0x9AB8FF, Nightcap);
            Row(GeneId.HeavyStep, Slot.Feet, Slot.None, 5, 0x5D6470, IronBoots);
            Row(GeneId.Berserker, Slot.Face, Slot.None, 4, 0xC8303A, Scar);
            Row(GeneId.Glutton, Slot.BeltRight, Slot.BeltLeft, 2, 0xA0522D, Drumstick);
            Row(GeneId.Teetotaler, Slot.BeltLeft, Slot.BeltRight, 2, 0x3D7BF2, Canteen);
            Row(GeneId.Hypochondriac, Slot.Neck, Slot.None, 4, 0xE8B04A, Scarf);
            Row(GeneId.Magpie, Slot.Neck, Slot.BeltRight, 2, 0xFFD23F, Trinkets);
            Row(GeneId.Collector, Slot.BeltBack, Slot.BeltRight, 3, 0x7A5232, Satchel);
            Row(GeneId.LateBloomer, Slot.HeadTop, Slot.None, 1, 0x58C24A, Sprout);
            Row(GeneId.EarlyRiser, Slot.HeadSide, Slot.None, 2, 0xF2762E, RoosterFeathers);
            Row(GeneId.Hoarder, Slot.Back, Slot.BeltBack, 8, 0x8A5A36, Pack);
            Row(GeneId.Showboat, Slot.ShoulderPads, Slot.Chest, 3, 0xFFD23F, Epaulettes);
            Row(GeneId.Gentle, Slot.HeadSide, Slot.Chest, 2, 0xF06BA8, Flower);

            // No row, by design: IronGut, Giant, Tiny and OldSoul change the body;
            // Haunted, Hothead, EchoBlade and GhostTouched are effects; Squeamish,
            // Seasick and ThinSkinned are tints; Optimist and Paranoid are faces;
            // ShakyHands and Restless are animation; MirrorHanded mirrors the body;
            // Colorblind changes only how the heir sees.
            return t;
        }

        /// <summary>The slots a class's own gear already fills.</summary>
        private static int ClassSlots(HeroClassId heroClass)
        {
            switch (heroClass)
            {
                case HeroClassId.Duelist: return Bit(Slot.HeadTop) | Bit(Slot.Cape);
                case HeroClassId.Brute: return Bit(Slot.HeadTop) | Bit(Slot.Cape);
                case HeroClassId.Alchemist: return Bit(Slot.Forehead) | Bit(Slot.Back) | Bit(Slot.Cape);
                case HeroClassId.Bard: return Bit(Slot.HeadTop) | Bit(Slot.Back) | Bit(Slot.Cape);
                default: return Bit(Slot.HeadTop) | Bit(Slot.Forehead) | Bit(Slot.Cape);
            }
        }

        private static int Bit(Slot slot) => 1 << (int)slot;

        /// <summary>Decides where every gene's look goes before anything is built, so the outfit can respect it.</summary>
        private static void PlaceGenes(Frame f)
        {
            var genes = f.Spec.Genes;
            if (genes == null || genes.Count == 0) return;

            // Highest priority first; ties keep the heir's gene order.
            var order = new List<GeneId>(genes.Count);
            for (int i = 0; i < genes.Count; i++)
            {
                int at = order.Count;
                while (at > 0 && Priority(order[at - 1]) < Priority(genes[i])) at--;
                order.Insert(at, genes[i]);
            }

            int taken = ClassSlots(f.Spec.HeroClass);
            for (int i = 0; i < order.Count; i++)
            {
                var row = Table[(int)order[i]];
                if (row == null || row.Primary == Slot.None)
                {
                    f.Placed[order[i]] = Slot.None;
                    continue;
                }

                Slot slot;
                if ((taken & Bit(row.Primary)) == 0) slot = row.Primary;
                else if (row.Fallback != Slot.None && (taken & Bit(row.Fallback)) == 0) slot = row.Fallback;
                else slot = Slot.Badge;
                if (slot != Slot.Badge) taken |= Bit(slot);
                f.Placed[order[i]] = slot;
            }

            Slot hands;
            f.Gloved = f.Placed.TryGetValue(GeneId.SteadyHands, out hands) && hands == Slot.Hands;
        }

        private static int Priority(GeneId gene)
        {
            var row = Table[(int)gene];
            return row != null ? row.Priority : 0;
        }

        /// <summary>Builds every gene's look in the slot it was given.</summary>
        private static void Genes(Frame f)
        {
            var genes = f.Spec.Genes;
            if (genes == null) return;
            for (int i = 0; i < genes.Count; i++)
            {
                var row = Table[(int)genes[i]];
                if (row == null || row.Build == null) continue;
                Slot slot;
                if (!f.Placed.TryGetValue(genes[i], out slot)) slot = row.Primary;
                if (slot == Slot.Badge) BadgePin(f, row.Badge, f.Badges++);
                else row.Build(f, MountFor(f, slot));
            }
        }

        private static Mount MountFor(Frame f, Slot slot)
        {
            switch (slot)
            {
                case Slot.HeadTop: return At(slot, f.Head, new Vector3(0, f.HeadTop - 0.03f, -0.03f), Vector3.zero, 1);
                case Slot.HeadSide: return At(slot, f.Head, f.FeatherAt, f.FeatherEuler, f.FeatherAt.x >= 0f ? 1 : -1, AccessoryScale);
                case Slot.Above: return At(slot, f.Head, new Vector3(0, f.HeadTop + 0.34f, -0.08f), Vector3.zero, 1, 1.15f);
                case Slot.Forehead: return At(slot, f.Head, new Vector3(0, 0.27f, -0.01f), Vector3.zero, 1);
                case Slot.Eyes: return At(slot, f.Head, new Vector3(0, 0.135f, 0.27f), Vector3.zero, 1);
                case Slot.Face: return At(slot, f.Head, new Vector3(-0.15f, 0.04f, 0.205f), new Vector3(0, -32, 0), -1);
                case Slot.Ears: return At(slot, f.Head, new Vector3(0, 0.1f, -0.01f), Vector3.zero, 1);
                case Slot.Neck: return At(slot, f.Body, new Vector3(0, f.NeckY - 0.1f, 0), Vector3.zero, 1);
                case Slot.Chest:
                    return At(slot, f.Body, new Vector3(-f.TorsoW * 0.22f, f.ShoulderY - 0.12f, f.TorsoD * 0.5f + 0.04f + f.Belly * 0.4f), Vector3.zero, -1);
                case Slot.BeltLeft: return OnBelt(f, slot, -BeltSideAngle, -1);
                case Slot.BeltRight: return OnBelt(f, slot, BeltSideAngle, 1);
                case Slot.BeltBack: return At(slot, f.Body, new Vector3(0, f.BeltY - 0.03f, -(f.BeltRz + 0.03f)), new Vector3(0, 180, 0), 1, AccessoryScale);
                case Slot.Back:
                {
                    float cape = f.Spec.HeroClass == HeroClassId.Knight ? 0.09f : f.Spec.HeroClass == HeroClassId.Brute ? 0.06f : 0f;
                    return At(slot, f.Body, new Vector3(0, f.ShoulderY - 0.16f, -(f.TorsoD * 0.5f + 0.03f + cape)), new Vector3(0, 180, 0), 1);
                }

                case Slot.Shoulder:
                    return At(slot, f.Body, new Vector3(-f.ShoulderX * 0.95f, f.ShoulderY + ShoulderLift(f), -0.02f), Vector3.zero, -1, 1.2f);
                case Slot.ShoulderPads: return At(slot, f.WeaponArm, new Vector3(0, 0.05f, 0), Vector3.zero, 1);
                case Slot.Arm: return At(slot, f.WeaponArm, new Vector3(0, -f.ArmLen * 0.7f, 0), Vector3.zero, 1);
                case Slot.Hands: return At(slot, f.WeaponHand, Vector3.zero, Vector3.zero, 1);
                default: return At(slot, f.Head, Vector3.zero, Vector3.zero, 1);
            }
        }

        /// <summary>
        /// Small things on the belt and hat are drawn larger than life, so
        /// they still read from the fight camera.
        /// </summary>
        private const float AccessoryScale = 1.35f;

        /// <summary>Belt items hang toward the back of the hips (degrees from the front), where the fight camera sees them past the arms and shield.</summary>
        private const float BeltSideAngle = 102f;

        private static Mount OnBelt(Frame f, Slot slot, float angle, int side)
        {
            float a = angle * Mathf.Deg2Rad;
            var at = new Vector3(Mathf.Sin(a) * (f.BeltRx + 0.03f), f.BeltY - 0.02f, Mathf.Cos(a) * (f.BeltRz + 0.03f));
            return At(slot, f.Body, at, new Vector3(0, angle, 0), side, AccessoryScale * 1.1f);
        }

        /// <summary>How far above the shoulder joint the top of the shoulder is: pauldrons and fur stand taller.</summary>
        private static float ShoulderLift(Frame f)
        {
            switch (f.Spec.HeroClass)
            {
                case HeroClassId.Knight: return 0.2f;
                case HeroClassId.Brute: return 0.2f;
                case HeroClassId.Bard: return 0.12f;
                default: return 0.09f;
            }
        }

        private static Mount At(Slot slot, Transform parent, Vector3 origin, Vector3 euler, int side, float scale = 1f) => new Mount
        {
            Slot = slot,
            Parent = parent,
            Origin = origin,
            Turn = Quaternion.Euler(euler),
            Scale = scale,
            Side = side,
        };

        /// <summary>The same mount on the other side of the body (arms, hands, ears, legs).</summary>
        private static Mount OtherSide(Frame f, Mount m)
        {
            var other = m;
            other.Side = -m.Side;
            if (m.Parent == f.WeaponArm) other.Parent = f.OffArm;
            else if (m.Parent == f.OffArm) other.Parent = f.WeaponArm;
            else if (m.Parent == f.WeaponHand) other.Parent = f.OffHand;
            else if (m.Parent == f.OffHand) other.Parent = f.WeaponHand;
            else other.Origin = new Vector3(-m.Origin.x, m.Origin.y, m.Origin.z);
            return other;
        }

        // ---------- Shapes relative to a mount ----------

        private static Vector3 MP(Mount m, Vector3 p) => m.Origin + m.Turn * (p * m.Scale);

        private static Vector3 ME(Mount m, Vector3 euler) => (m.Turn * Quaternion.Euler(euler)).eulerAngles;

        private static void MBall(Frame f, Mount m, Vector3 p, Vector3 size, Color c, Vector3 euler = default, float emission = 0f) =>
            f.Kit.Ball(m.Parent, MP(m, p), size * m.Scale, c, ME(m, euler), emission);

        private static void MBox(Frame f, Mount m, Vector3 p, Vector3 size, Color c, Vector3 euler = default, float emission = 0f) =>
            f.Kit.Box(m.Parent, MP(m, p), size * m.Scale, c, ME(m, euler), emission);

        private static void MPill(Frame f, Mount m, Vector3 p, Vector3 size, Color c, Vector3 euler = default, float emission = 0f) =>
            f.Kit.Pill(m.Parent, MP(m, p), size * m.Scale, c, ME(m, euler), emission);

        private static void MCan(Frame f, Mount m, Vector3 p, Vector3 size, Color c, Vector3 euler = default, float emission = 0f) =>
            f.Kit.Can(m.Parent, MP(m, p), size * m.Scale, c, ME(m, euler), emission);

        private static void MCone(Frame f, Mount m, Vector3 p, Vector3 size, Color c, Vector3 euler = default, float emission = 0f) =>
            f.Kit.Cone(m.Parent, MP(m, p), size * m.Scale, c, ME(m, euler), emission);

        private static void MRing(Frame f, Mount m, Vector3 p, Vector3 size, Color c, Vector3 euler = default, float emission = 0f) =>
            f.Kit.Ring(m.Parent, MP(m, p), size * m.Scale, c, ME(m, euler), emission);

        /// <summary>A child pivot at a mount point; shapes added to the returned mount move with it.</summary>
        private static Mount Hang(Frame f, Mount m, string name, Vector3 p, Vector3 euler = default)
        {
            var pivot = f.Kit.Pivot(m.Parent, name, MP(m, p), ME(m, euler));
            var child = m;
            child.Parent = pivot;
            child.Origin = Vector3.zero;
            child.Turn = Quaternion.identity;
            return child;
        }

        // ---------- Badges ----------

        /// <summary>
        /// A small enamel patch on the outside of the weapon arm, below the
        /// shoulder: the look that found no room. The arm shows from behind
        /// and from the side whatever the class wears on its back.
        /// </summary>
        private static void BadgePin(Frame f, Color color, int index)
        {
            float lift = f.Spec.HeroClass == HeroClassId.Knight ? -0.24f : -0.14f;
            var at = new Vector3(f.ArmT * 0.52f + 0.012f, lift - index * 0.1f, -0.025f);
            var m = At(Slot.Badge, f.WeaponArm, at, new Vector3(0, 105, 0), 1, AccessoryScale);
            MCan(f, m, Vector3.zero, new Vector3(0.1f, 0.014f, 0.1f), color, new Vector3(90, 0, 0), 0.35f);
            MRing(f, m, new Vector3(0, 0, 0.004f), new Vector3(0.1f, 0.12f, 0.1f), Gold, new Vector3(90, 0, 0), 0.3f);
            MBall(f, m, new Vector3(0, 0, 0.012f), new Vector3(0.03f, 0.03f, 0.014f), Color.white, emission: 1.2f);
        }

        // ---------- Gifts ----------

        private static void HawkFeather(Frame f, Mount m)
        {
            var quill = Hang(f, m, "Feather", Vector3.zero, new Vector3(-10, 0, 8f * m.Side));
            var brown = Palette.Hex(0x8A5A2E);
            var cream = Palette.Hex(0xF1E2C0);
            MPill(f, quill, new Vector3(0, 0.17f, 0), new Vector3(0.075f, 0.17f, 0.025f), brown);
            for (int i = 0; i < 3; i++) MBox(f, quill, new Vector3(0, 0.08f + i * 0.08f, 0), new Vector3(0.072f, 0.018f, 0.03f), Palette.Hex(0x4B2F22), new Vector3(0, 0, 18));
            MBall(f, quill, new Vector3(0, 0.33f, 0), new Vector3(0.05f, 0.07f, 0.025f), cream);
            MCan(f, quill, new Vector3(0, 0.0f, 0), new Vector3(0.015f, 0.06f, 0.015f), cream);
            Sway(f, quill.Parent, 5f, 0.6f, 0.35f);
        }

        private static void Clover(Frame f, Mount m)
        {
            var charm = Hang(f, m, "Clover", Vector3.zero);
            MCan(f, charm, new Vector3(0, -0.05f, 0), new Vector3(0.014f, 0.05f, 0.014f), Gold, emission: 0.3f);
            MRing(f, charm, new Vector3(0, -0.14f, 0.01f), new Vector3(0.17f, 0.2f, 0.17f), Gold, new Vector3(90, 0, 0), 0.4f);
            for (int i = 0; i < 4; i++)
            {
                float a = (45f + i * 90f) * Mathf.Deg2Rad;
                MBall(f, charm, new Vector3(Mathf.Cos(a) * 0.035f, -0.14f + Mathf.Sin(a) * 0.035f, 0.012f), new Vector3(0.06f, 0.06f, 0.025f), Leaf, emission: 0.35f);
            }

            MBox(f, charm, new Vector3(0.01f, -0.2f, 0.012f), new Vector3(0.012f, 0.05f, 0.012f), LeafDark, new Vector3(0, 0, 20));
            Sway(f, charm.Parent, 6f, 0.8f, 0.7f);
        }

        /// <summary>Grey stone plates where the skin shows, and rocky lumps on the shoulders that read from behind.</summary>
        private static void StonePatches(Frame f, Mount m)
        {
            var k = f.Kit;
            var h = f.Head;
            k.Box(h, new Vector3(-0.165f, 0.03f, 0.17f), new Vector3(0.14f, 0.11f, 0.06f), Stone, new Vector3(0, -38, 18));
            k.Box(h, new Vector3(-0.2f, 0.11f, 0.12f), new Vector3(0.08f, 0.07f, 0.05f), StoneLight, new Vector3(0, -50, -12));
            k.Box(h, new Vector3(0.17f, 0.21f, 0.15f), new Vector3(0.1f, 0.07f, 0.05f), Stone, new Vector3(0, 38, 24));
            for (int s = -1; s <= 1; s += 2)
            {
                k.Box(f.Body, new Vector3(f.ShoulderX * 0.55f * s, f.ShoulderY + 0.1f, -0.06f), new Vector3(0.16f, 0.11f, 0.15f), Stone, new Vector3(12, 20f * s, 14f * s));
                k.Box(f.Body, new Vector3(f.ShoulderX * 0.42f * s, f.ShoulderY + 0.14f, -0.1f), new Vector3(0.08f, 0.07f, 0.08f), StoneLight, new Vector3(-10, 30f * s, -8f * s));
                var hand = s > 0 ? f.WeaponHand : f.OffHand;
                k.Box(hand, new Vector3(0.06f * s, 0.01f, 0.0f), new Vector3(0.07f, 0.13f, 0.13f), Stone, new Vector3(0, 0, 10f * s));
                var arm = s > 0 ? f.WeaponArm : f.OffArm;
                k.Box(arm, new Vector3(f.ArmT * 0.5f * s, -f.ArmLen * 1.25f, -0.02f), new Vector3(0.09f, 0.17f, 0.14f), Stone, new Vector3(0, 0, -8f * s));
                k.Box(arm, new Vector3(f.ArmT * 0.45f * s, -f.ArmLen * 1.5f, -0.06f), new Vector3(0.07f, 0.08f, 0.08f), StoneLight, new Vector3(20, 0, 12f * s));
            }

            k.Box(f.Body, new Vector3(0.02f, f.NeckY - 0.06f, -0.085f), new Vector3(0.12f, 0.08f, 0.05f), Stone, new Vector3(10, 0, 15));
        }

        private static void Ruff(Frame f, Mount m)
        {
            // A gold earring always; the ruff collar only when the neck is free.
            f.Kit.Ball(f.Head, new Vector3(0.255f, 0.02f, -0.01f), Vector3.one * 0.05f, Gold, emission: 0.5f);
            f.Kit.Ring(f.Head, new Vector3(0.255f, 0.05f, -0.01f), new Vector3(0.05f, 0.3f, 0.05f), Gold, new Vector3(0, 0, 90), 0.4f);
            if (m.Slot != Slot.Neck) return;
            for (int i = 0; i < 14; i++)
            {
                float a = i / 14f * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                MBall(f, m, dir * 0.17f + new Vector3(0, (i % 2) * 0.012f, 0), new Vector3(0.11f, 0.07f, 0.11f), Wool, new Vector3(0, a * Mathf.Rad2Deg, 0));
            }

            MRing(f, m, new Vector3(0, -0.03f, 0), new Vector3(0.36f, 0.25f, 0.36f), Palette.Hex(0xD9DEE8));
        }

        private static void AnkleWings(Frame f, Mount m)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                var leg = s > 0 ? f.Rig.rightLeg : f.Rig.leftLeg;
                var ankle = At(Slot.Feet, leg, new Vector3(s * f.LegT * 0.7f, -f.Hip + 0.2f, -0.03f), Vector3.zero, s, 1.6f);
                for (int i = 0; i < 3; i++)
                {
                    float len = 0.12f - i * 0.025f;
                    MPill(f, ankle, new Vector3(0.01f * s, 0.02f + i * 0.015f, -0.05f - i * 0.01f), new Vector3(0.04f, len, 0.02f),
                        i == 0 ? Palette.Hex(0xF5F2FF) : Palette.Hex(0xCDE9FF), new Vector3(-(55f + i * 18f), 0, -12f * s), 0.2f);
                }
            }
        }

        private static void Book(Frame f, Mount m)
        {
            var cover = Palette.Hex(0x8E3424);
            MBox(f, m, new Vector3(0, -0.12f, 0.04f), new Vector3(0.2f, 0.26f, 0.07f), cover, new Vector3(0, 0, 6));
            MBox(f, m, new Vector3(0.012f, -0.12f, 0.04f), new Vector3(0.185f, 0.24f, 0.075f), Ivory, new Vector3(0, 0, 6));
            MBox(f, m, new Vector3(-0.004f, -0.12f, 0.045f), new Vector3(0.2f, 0.26f, 0.06f), cover, new Vector3(0, 0, 6));
            MBox(f, m, new Vector3(0, -0.12f, 0.08f), new Vector3(0.05f, 0.08f, 0.01f), Gold, new Vector3(0, 0, 6), 0.3f);
            MBox(f, m, new Vector3(0.03f, -0.28f, 0.05f), new Vector3(0.025f, 0.08f, 0.01f), f.Crest, new Vector3(0, 0, 10));
            MBox(f, m, new Vector3(0, -0.04f, 0.04f), new Vector3(0.04f, 0.1f, 0.085f), LeatherDark);
        }

        private static void BellEarring(Frame f, Mount m)
        {
            float x = f.Gear == Headgear.Helmet ? 0.31f : 0.258f;
            for (int s = -1; s <= 1; s += 2)
            {
                var ear = At(Slot.Ears, f.Head, new Vector3(x * s, -0.01f, -0.01f), Vector3.zero, s, AccessoryScale);
                MRing(f, ear, new Vector3(0, 0.03f, 0), new Vector3(0.04f, 0.3f, 0.04f), Gold, new Vector3(0, 0, 90), 0.4f);
                MCone(f, ear, new Vector3(0, -0.025f, 0), new Vector3(0.07f, 0.07f, 0.07f), Gold, emission: 0.45f);
                MBall(f, ear, new Vector3(0, -0.065f, 0), Vector3.one * 0.03f, GoldDark);
            }
        }

        /// <summary>A little fox on the off shoulder, turned to watch the camera; its tail hangs down the back.</summary>
        private static void Pet(Frame f, Mount m)
        {
            var pet = Hang(f, m, "Pet", Vector3.zero, new Vector3(0, 200, 0));
            MBall(f, pet, new Vector3(0, 0.1f, 0), new Vector3(0.2f, 0.22f, 0.2f), Fur);
            MBall(f, pet, new Vector3(0, 0.08f, 0.07f), new Vector3(0.13f, 0.15f, 0.08f), FurLight);
            MBall(f, pet, new Vector3(0, 0.26f, 0.03f), new Vector3(0.19f, 0.16f, 0.17f), Fur);
            MBall(f, pet, new Vector3(0, 0.23f, 0.11f), new Vector3(0.09f, 0.07f, 0.11f), FurLight);
            MBall(f, pet, new Vector3(0, 0.25f, 0.17f), Vector3.one * 0.035f, Ink);
            for (int s = -1; s <= 1; s += 2)
            {
                MCone(f, pet, new Vector3(0.065f * s, 0.36f, 0.01f), new Vector3(0.07f, 0.1f, 0.04f), Fur, new Vector3(0, 0, -16f * s));
                MCone(f, pet, new Vector3(0.065f * s, 0.355f, 0.018f), new Vector3(0.04f, 0.07f, 0.02f), Ink, new Vector3(0, 0, -16f * s));
                MBall(f, pet, new Vector3(0.045f * s, 0.29f, 0.1f), new Vector3(0.035f, 0.04f, 0.02f), Ink);
                MBall(f, pet, new Vector3(0.05f * s, 0.3f, 0.108f), Vector3.one * 0.012f, Color.white, emission: 2f);
                MBall(f, pet, new Vector3(0.05f * s, 0.0f, 0.06f), new Vector3(0.06f, 0.05f, 0.08f), Fur);
            }

            var tail = Hang(f, pet, "Tail", new Vector3(0, 0.05f, -0.08f), new Vector3(-30, 0, 0));
            MPill(f, tail, new Vector3(0, -0.12f, -0.02f), new Vector3(0.11f, 0.14f, 0.11f), Fur, new Vector3(-20, 0, 0));
            MBall(f, tail, new Vector3(0, -0.27f, -0.07f), new Vector3(0.1f, 0.12f, 0.1f), FurLight);
            Sway(f, pet.Parent, 2.5f, 0.5f, 0.4f);
            Sway(f, tail.Parent, 9f, 0.9f, 0.6f);
        }

        private static void EmberVeins(Frame f, Mount m) => Veins(f, Ember, 2.2f);

        private static void CursedVeins(Frame f, Mount m)
        {
            Veins(f, Curse, 0.35f);
            // Dark rings under the eyes.
            for (int s = -1; s <= 1; s += 2) f.Kit.Ball(f.Head, new Vector3(0.097f * s, 0.075f, 0.215f), new Vector3(0.11f, 0.04f, 0.03f), Palette.Hex(0x4A2A55));
        }

        /// <summary>Zig-zag cracks on the cheeks, the back of the neck and the hands.</summary>
        private static void Veins(Frame f, Color color, float glow)
        {
            var k = f.Kit;
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 3; i++)
                {
                    k.Box(f.Head, new Vector3((0.205f - i * 0.012f) * s, 0.06f - i * 0.045f, 0.14f + i * 0.02f), new Vector3(0.014f, 0.06f, 0.012f), color,
                        new Vector3(0, 40f * s, (i % 2 == 0 ? 28f : -28f) * s), glow);
                }

                var hand = s > 0 ? f.WeaponHand : f.OffHand;
                k.Box(hand, new Vector3(0.06f * s, 0.03f, 0.0f), new Vector3(0.012f, 0.07f, 0.012f), color, new Vector3(0, 0, 25), glow);
                k.Box(hand, new Vector3(0.062f * s, -0.02f, 0.02f), new Vector3(0.012f, 0.05f, 0.012f), color, new Vector3(0, 0, -25), glow);
                var arm = s > 0 ? f.WeaponArm : f.OffArm;
                k.Box(arm, new Vector3(f.ArmT * 0.5f * s, -f.ArmLen * 1.3f, -0.02f), new Vector3(0.012f, 0.12f, 0.012f), color, new Vector3(0, 0, 20f * s), glow);
                k.Box(f.Head, new Vector3(0.1f * s, 0.0f, -0.2f), new Vector3(0.014f, 0.09f, 0.012f), color, new Vector3(-30, 0, 25f * s), glow);
            }

            for (int i = 0; i < 3; i++)
            {
                k.Box(f.Body, new Vector3(0.02f - i * 0.02f, f.NeckY - 0.04f - i * 0.05f, -0.09f - i * 0.01f), new Vector3(0.016f, 0.06f, 0.012f), color,
                    new Vector3(0, 0, i % 2 == 0 ? 25f : -25f), glow);
            }
        }

        /// <summary>A gold star that floats over the head (or a medal on the chest when the head is busy).</summary>
        private static void Star(Frame f, Mount m)
        {
            bool floating = m.Slot == Slot.Above;
            var star = floating ? Hang(f, m, "Star", Vector3.zero) : m;
            if (!floating)
            {
                MBox(f, m, new Vector3(0, 0.06f, 0), new Vector3(0.07f, 0.12f, 0.015f), f.Crest);
                star.Scale = 0.55f;
                star.Origin = MP(m, new Vector3(0, -0.02f, 0.02f));
            }

            for (int i = 0; i < 5; i++)
            {
                float a = 90f + i * 72f;
                var dir = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad), 0);
                MCone(f, star, dir * 0.07f, new Vector3(0.08f, 0.1f, 0.05f), Gold, new Vector3(0, 0, a - 90f), 0.9f);
            }

            MBall(f, star, Vector3.zero, new Vector3(0.1f, 0.1f, 0.06f), Gold, emission: 1f);
            if (floating) f.Floaters.Add(star.Parent);
        }

        private static void Cuffs(Frame f, Mount m)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                var hand = s > 0 ? f.WeaponHand : f.OffHand;
                f.Kit.Ring(hand, new Vector3(0, 0.07f, 0), new Vector3(f.HandSize * 1.15f, 0.4f, f.HandSize * 1.15f), Gold, emission: 0.35f);
                f.Kit.Can(hand, new Vector3(0, 0.075f, 0), new Vector3(f.HandSize * 1.05f, 0.03f, f.HandSize * 1.05f), Palette.Hex(0x5B3A29));
            }
        }

        /// <summary>A headband with its knot and tails at the back; on the arm when the forehead is taken.</summary>
        private static void Headband(Frame f, Mount m)
        {
            bool head = m.Slot == Slot.Forehead;
            float radius = head ? 0.54f : f.ArmT * 1.25f;
            MRing(f, m, Vector3.zero, new Vector3(radius, head ? 0.45f : 0.5f, radius), f.Crest, new Vector3(head ? -8 : 0, 0, 0));
            var back = head ? new Vector3(0, -0.01f, -0.27f) : new Vector3(f.ArmT * 0.62f, 0, 0);
            MBall(f, m, back, Vector3.one * 0.075f, f.Crest);
            var tails = Hang(f, m, "BandTails", back, head ? new Vector3(-20, 0, 0) : new Vector3(0, 0, 30));
            for (int s = -1; s <= 1; s += 2) MBox(f, tails, new Vector3(0.03f * s, -0.09f, -0.01f), new Vector3(0.05f, 0.18f, 0.015f), f.Crest, new Vector3(0, 0, 14f * s));
            Sway(f, tails.Parent, 7f, 0.8f, 0.7f);
        }

        // ---------- Burdens ----------

        private static void Earmuffs(Frame f, Mount m)
        {
            var muff = Palette.Hex(0xF2A7C6);
            float x = f.Gear == Headgear.Helmet ? 0.33f : 0.27f;
            for (int s = -1; s <= 1; s += 2)
            {
                f.Kit.Ball(f.Head, new Vector3(x * s, 0.1f, -0.01f), new Vector3(0.14f, 0.21f, 0.2f), muff);
                f.Kit.Ball(f.Head, new Vector3((x + 0.06f) * s, 0.1f, -0.01f), new Vector3(0.06f, 0.14f, 0.14f), Wool);
            }

            float top = Mathf.Max(f.HeadTop, 0.42f) - 0.1f + 0.05f;
            f.Kit.Arc(f.Head, new Vector3(0, 0.1f, -0.01f), new Vector2(x, top), 0, 180, 9, new Vector2(0.035f, 0.05f), IronLight);
        }

        /// <summary>A hanging lantern: Night-Blind keeps a light. Its glass flickers and casts a halo (see Extras).</summary>
        private static void Lantern(Frame f, Mount m)
        {
            var lamp = Hang(f, m, "Lantern", new Vector3(0, -0.02f, 0.05f));
            MCan(f, lamp, new Vector3(0, -0.04f, 0), new Vector3(0.012f, 0.04f, 0.012f), Iron);
            MRing(f, lamp, new Vector3(0, -0.07f, 0), new Vector3(0.05f, 0.3f, 0.05f), Iron, new Vector3(0, 0, 90));
            MCone(f, lamp, new Vector3(0, -0.12f, 0), new Vector3(0.14f, 0.07f, 0.14f), Iron);
            MCan(f, lamp, new Vector3(0, -0.22f, 0), new Vector3(0.11f, 0.08f, 0.11f), Lamp, emission: 1.6f);
            MBall(f, lamp, new Vector3(0, -0.22f, 0), new Vector3(0.05f, 0.08f, 0.05f), Color.white, emission: 3f);
            for (int i = 0; i < 4; i++)
            {
                float a = (45f + i * 90f) * Mathf.Deg2Rad;
                MBox(f, lamp, new Vector3(Mathf.Cos(a) * 0.058f, -0.22f, Mathf.Sin(a) * 0.058f), new Vector3(0.016f, 0.17f, 0.016f), Iron);
            }

            MCan(f, lamp, new Vector3(0, -0.31f, 0), new Vector3(0.14f, 0.02f, 0.14f), Iron);
            Sway(f, lamp.Parent, 5f, 0.7f, 0.8f);
            f.Lantern = lamp.Parent;
        }

        private static void Glasses(Frame f, Mount m)
        {
            var frame = Palette.Hex(0x3A2A22);
            for (int s = -1; s <= 1; s += 2)
            {
                MRing(f, m, new Vector3(0.097f * s, -0.004f, 0), new Vector3(0.16f, 0.25f, 0.16f), frame, new Vector3(90, 0, 0));
                MBox(f, m, new Vector3(0.11f * s, 0.035f, -0.005f), new Vector3(0.03f, 0.022f, 0.01f), Color.white, new Vector3(0, 0, 30f * s), 1.4f);
                MBox(f, m, new Vector3(0.19f * s, 0.0f, -0.11f), new Vector3(0.015f, 0.015f, 0.22f), frame, new Vector3(0, 12f * s, 0));
            }

            MBox(f, m, new Vector3(0, 0.005f, 0.005f), new Vector3(0.05f, 0.015f, 0.015f), frame);
        }

        private static void Plaster(Frame f, Mount m)
        {
            var tape = Palette.Hex(0xF2D3A8);
            if (m.Slot == Slot.Forehead)
            {
                // A bump with a plaster across it.
                f.Kit.Ball(f.Head, new Vector3(0.07f, 0.28f, 0.2f), new Vector3(0.1f, 0.08f, 0.08f), f.SkinShade);
                f.Kit.Box(f.Head, new Vector3(0.07f, 0.28f, 0.24f), new Vector3(0.12f, 0.04f, 0.015f), tape, new Vector3(-20, 0, 35));
                f.Kit.Box(f.Head, new Vector3(0.07f, 0.28f, 0.242f), new Vector3(0.12f, 0.04f, 0.015f), tape, new Vector3(-20, 0, -35));
                return;
            }

            MBox(f, m, Vector3.zero, new Vector3(0.16f, 0.05f, 0.015f), tape, new Vector3(0, 0, 40));
            MBox(f, m, new Vector3(0, 0, 0.003f), new Vector3(0.16f, 0.05f, 0.015f), tape, new Vector3(0, 0, -40));
        }

        /// <summary>A thought cloud that bobs above the head, with a trail of puffs down to it.</summary>
        private static void Cloud(Frame f, Mount m)
        {
            float size = m.Slot == Slot.Above ? 1f : 0.7f;
            var cloud = Hang(f, m, "Cloud", m.Slot == Slot.Above ? Vector3.zero : new Vector3(0, 0.2f, 0));
            cloud.Scale = size;
            MBall(f, cloud, Vector3.zero, new Vector3(0.22f, 0.17f, 0.18f), Wool, emission: 0.35f);
            MBall(f, cloud, new Vector3(-0.12f, -0.02f, 0), new Vector3(0.16f, 0.13f, 0.14f), Wool, emission: 0.35f);
            MBall(f, cloud, new Vector3(0.12f, -0.02f, 0.01f), new Vector3(0.16f, 0.13f, 0.14f), Wool, emission: 0.35f);
            MBall(f, cloud, new Vector3(0.04f, 0.08f, -0.02f), new Vector3(0.15f, 0.13f, 0.14f), Wool, emission: 0.35f);
            MBall(f, cloud, new Vector3(-0.1f, -0.15f, 0.02f), Vector3.one * 0.06f, Wool, emission: 0.35f);
            MBall(f, cloud, new Vector3(-0.15f, -0.22f, 0.03f), Vector3.one * 0.04f, Wool, emission: 0.35f);
            f.Floaters.Add(cloud.Parent);
        }

        // ---------- Quirks ----------

        private static void Crystals(Frame f, Mount m)
        {
            if (m.Slot == Slot.ShoulderPads)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    var arm = s > 0 ? f.WeaponArm : f.OffArm;
                    var at = At(Slot.ShoulderPads, arm, new Vector3(0.04f * s, f.Spec.HeroClass == HeroClassId.Knight ? 0.12f : 0.07f, -0.02f), Vector3.zero, s);
                    CrystalCluster(f, at, s);
                }

                return;
            }

            var back = m;
            back.Origin = MP(m, new Vector3(0, 0.12f, 0.04f));
            CrystalCluster(f, back, 1);
        }

        private static void CrystalCluster(Frame f, Mount m, int side)
        {
            MCone(f, m, new Vector3(0, 0.08f, 0), new Vector3(0.09f, 0.22f, 0.09f), Crystal, new Vector3(0, 0, -10f * side), 1.1f);
            MCone(f, m, new Vector3(0.06f * side, 0.04f, -0.03f), new Vector3(0.07f, 0.15f, 0.07f), Crystal, new Vector3(-14, 0, -42f * side), 1.1f);
            MCone(f, m, new Vector3(-0.04f * side, 0.04f, 0.04f), new Vector3(0.06f, 0.12f, 0.06f), Palette.Hex(0x8FD8FF), new Vector3(22, 0, 26f * side), 1.1f);
        }

        /// <summary>A long striped nightcap with a pompom that flops; a pillow strapped at the back when the head is taken.</summary>
        private static void Nightcap(Frame f, Mount m)
        {
            var stripe = Palette.Hex(0x9AB8FF);
            if (m.Slot == Slot.HeadTop)
            {
                MRing(f, m, new Vector3(0, -0.05f, 0), new Vector3(0.5f, 0.6f, 0.5f), Wool);
                MCone(f, m, new Vector3(0, 0.09f, -0.02f), new Vector3(0.44f, 0.3f, 0.44f), stripe, new Vector3(-12, 0, 0));
                MRing(f, m, new Vector3(0, 0.06f, -0.01f), new Vector3(0.38f, 0.4f, 0.38f), Wool, new Vector3(-12, 0, 0));
                var tip = Hang(f, m, "CapTip", new Vector3(0, 0.22f, -0.05f), new Vector3(-60, 0, 0));
                MCone(f, tip, new Vector3(0, 0.08f, 0), new Vector3(0.18f, 0.2f, 0.18f), stripe);
                MRing(f, tip, new Vector3(0, 0.05f, 0), new Vector3(0.15f, 0.4f, 0.15f), Wool);
                MBall(f, tip, new Vector3(0, 0.2f, 0), Vector3.one * 0.11f, Wool, emission: 0.2f);
                Sway(f, tip.Parent, 6f, 0.5f, 0.6f);
                return;
            }

            MBall(f, m, new Vector3(0, 0.02f, 0.06f), new Vector3(0.36f, 0.2f, 0.14f), Wool);
            MBox(f, m, new Vector3(0, 0.02f, 0.06f), new Vector3(0.36f, 0.035f, 0.15f), stripe);
            MBox(f, m, new Vector3(0, 0.02f, 0.06f), new Vector3(0.04f, 0.22f, 0.16f), LeatherDark);
        }

        private static void IronBoots(Frame f, Mount m)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                var leg = s > 0 ? f.Rig.rightLeg : f.Rig.leftLeg;
                float floor = -f.Hip;
                float w = f.LegT;
                f.Kit.Ball(leg, new Vector3(0, floor + 0.1f, 0.05f), new Vector3(w * 1.85f, 0.24f, w * 2.35f), Iron);
                f.Kit.Box(leg, new Vector3(0, floor + 0.03f, 0.05f), new Vector3(w * 1.85f, 0.06f, w * 2.35f), Palette.Hex(0x3A3F48));
                f.Kit.Can(leg, new Vector3(0, floor + 0.24f, 0), new Vector3(w * 1.6f, 0.08f, w * 1.6f), IronLight);
                f.Kit.Ring(leg, new Vector3(0, floor + 0.24f, 0), new Vector3(w * 1.75f, 0.6f, w * 1.75f), Iron);
                for (int i = -1; i <= 1; i += 2) f.Kit.Ball(leg, new Vector3(w * 0.8f * i, floor + 0.24f, 0), Vector3.one * 0.05f, Gold, emission: 0.25f);
            }
        }

        private static void Scar(Frame f, Mount m)
        {
            var scar = Palette.Hex(0xC8606A);
            var k = f.Kit;
            k.Box(f.Head, new Vector3(-0.1f, 0.15f, 0.258f), new Vector3(0.032f, 0.24f, 0.014f), scar, new Vector3(-8, 0, -12));
            for (int i = 0; i < 3; i++) k.Box(f.Head, new Vector3(-0.1f + 0.008f * (i - 1), 0.1f + i * 0.05f, 0.262f), new Vector3(0.05f, 0.012f, 0.01f), scar, new Vector3(0, 0, 10));
            // Red war paint across the other cheek, Berserker's colour.
            k.Box(f.Head, new Vector3(0.13f, 0.04f, 0.215f), new Vector3(0.1f, 0.025f, 0.02f), Palette.Hex(0xC8303A), new Vector3(0, 30, -12));
            k.Box(f.Head, new Vector3(0.13f, 0.0f, 0.215f), new Vector3(0.1f, 0.025f, 0.02f), Palette.Hex(0xC8303A), new Vector3(0, 30, -12));
        }

        private static void Drumstick(Frame f, Mount m)
        {
            var meat = Hang(f, m, "Drumstick", new Vector3(0, -0.02f, 0.05f), new Vector3(0, 0, 30));
            MCan(f, meat, new Vector3(0, -0.04f, 0), new Vector3(0.012f, 0.04f, 0.012f), Leather);
            MBall(f, meat, new Vector3(0, -0.2f, 0), new Vector3(0.14f, 0.18f, 0.13f), Palette.Hex(0xA0522D));
            MBall(f, meat, new Vector3(-0.02f, -0.17f, 0.04f), new Vector3(0.06f, 0.06f, 0.04f), Palette.Hex(0xC9783F));
            MPill(f, meat, new Vector3(0, -0.06f, 0), new Vector3(0.04f, 0.07f, 0.04f), Ivory);
            for (int s = -1; s <= 1; s += 2) MBall(f, meat, new Vector3(0.025f * s, -0.0f, 0), Vector3.one * 0.045f, Ivory);
            Sway(f, meat.Parent, 4f, 0.7f, 0.7f);
        }

        private static void Canteen(Frame f, Mount m)
        {
            var blue = Palette.Hex(0x3D7BF2);
            MBall(f, m, new Vector3(0, -0.13f, 0.04f), new Vector3(0.18f, 0.2f, 0.08f), blue);
            MRing(f, m, new Vector3(0, -0.13f, 0.04f), new Vector3(0.2f, 0.4f, 0.2f), Leather, new Vector3(90, 0, 0));
            MCan(f, m, new Vector3(0, -0.02f, 0.04f), new Vector3(0.05f, 0.03f, 0.05f), Wood);
            MBall(f, m, new Vector3(0, -0.13f, 0.08f), new Vector3(0.05f, 0.065f, 0.02f), Color.white, emission: 0.6f);
        }

        /// <summary>A thick striped scarf wound round the neck; its tails hang down the back.</summary>
        private static void Scarf(Frame f, Mount m)
        {
            var wool = Palette.Hex(0xE8B04A);
            var band = Palette.Hex(0xC8303A);
            for (int i = 0; i < 10; i++)
            {
                float a = i / 10f * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                MBall(f, m, dir * 0.13f + new Vector3(0, 0.02f, 0), new Vector3(0.15f, 0.13f, 0.15f), i % 3 == 0 ? band : wool, new Vector3(0, a * Mathf.Rad2Deg, 0));
            }

            var tails = Hang(f, m, "ScarfTails", new Vector3(0.06f, 0.0f, -0.16f), new Vector3(-10, 0, 0));
            MBox(f, tails, new Vector3(0, -0.15f, -0.02f), new Vector3(0.11f, 0.3f, 0.05f), wool, new Vector3(0, 0, -6));
            MBox(f, tails, new Vector3(0.07f, -0.12f, -0.03f), new Vector3(0.1f, 0.24f, 0.05f), wool, new Vector3(0, 0, 12));
            MBox(f, tails, new Vector3(0, -0.24f, -0.025f), new Vector3(0.115f, 0.04f, 0.055f), band, new Vector3(0, 0, -6));
            MBox(f, tails, new Vector3(0.08f, -0.2f, -0.035f), new Vector3(0.105f, 0.04f, 0.055f), band, new Vector3(0, 0, 12));
            Sway(f, tails.Parent, 4f, 0.5f, 0.6f);
        }

        private static void Trinkets(Frame f, Mount m)
        {
            var gem = new[] { Palette.Hex(0xE2405A), Palette.Hex(0x3D7BF2), Palette.Hex(0x2FBF71) };
            if (m.Slot == Slot.Neck)
            {
                MRing(f, m, new Vector3(0, 0.01f, 0.02f), new Vector3(0.38f, 0.15f, 0.42f), Gold, new Vector3(-24, 0, 0), 0.3f);
                for (int i = 0; i < 5; i++)
                {
                    float a = (-50f + i * 25f) * Mathf.Deg2Rad;
                    var at = new Vector3(Mathf.Sin(a) * 0.17f, -0.07f - 0.02f * (2 - Mathf.Abs(i - 2)), Mathf.Cos(a) * 0.2f + 0.02f);
                    if (i % 2 == 0) MCan(f, m, at, new Vector3(0.07f, 0.012f, 0.07f), Gold, new Vector3(70, 0, 0), 0.6f);
                    else MBall(f, m, at, Vector3.one * 0.055f, gem[i % 3], emission: 0.9f);
                }

                return;
            }

            var pouch = Hang(f, m, "Trinkets", new Vector3(0, -0.02f, 0.05f));
            MBall(f, pouch, new Vector3(0, -0.12f, 0), new Vector3(0.16f, 0.17f, 0.12f), Palette.Hex(0x6E2B3A));
            for (int i = 0; i < 3; i++) MBall(f, pouch, new Vector3(-0.04f + i * 0.04f, -0.04f, 0.0f), Vector3.one * 0.045f, gem[i], emission: 0.9f);
            MCan(f, pouch, new Vector3(0.02f, -0.15f, 0.065f), new Vector3(0.06f, 0.01f, 0.06f), Gold, new Vector3(90, 0, 0), 0.6f);
            Sway(f, pouch.Parent, 4f, 0.7f, 0.7f);
        }

        private static void Satchel(Frame f, Mount m)
        {
            var bag = Palette.Hex(0x7A5232);
            MBox(f, m, new Vector3(0, -0.1f, 0.06f), new Vector3(0.32f, 0.22f, 0.13f), bag);
            MBox(f, m, new Vector3(0, -0.04f, 0.13f), new Vector3(0.33f, 0.12f, 0.02f), Palette.Hex(0x5E3E25), new Vector3(10, 0, 0));
            MBox(f, m, new Vector3(0, -0.08f, 0.145f), new Vector3(0.05f, 0.05f, 0.01f), Gold, emission: 0.3f);
            MCan(f, m, new Vector3(-0.1f, 0.04f, 0.06f), new Vector3(0.05f, 0.1f, 0.05f), Ivory, new Vector3(0, 0, 14));
            MCan(f, m, new Vector3(0.08f, 0.04f, 0.05f), new Vector3(0.06f, 0.06f, 0.06f), Palette.Hex(0x9FF0FF), emission: 0.6f);
            MBall(f, m, new Vector3(0.08f, 0.09f, 0.05f), Vector3.one * 0.035f, Wood);
        }

        private static void Sprout(Frame f, Mount m)
        {
            var sprout = Hang(f, m, "Sprout", Vector3.zero);
            MCan(f, sprout, new Vector3(0, 0.06f, 0), new Vector3(0.025f, 0.06f, 0.025f), LeafDark);
            MBall(f, sprout, new Vector3(-0.06f, 0.13f, 0), new Vector3(0.11f, 0.035f, 0.07f), Leaf, new Vector3(0, 0, 25), 0.2f);
            MBall(f, sprout, new Vector3(0.06f, 0.15f, 0), new Vector3(0.11f, 0.035f, 0.07f), Leaf, new Vector3(0, 0, -25), 0.2f);
            Sway(f, sprout.Parent, 8f, 0.6f, 0.5f);
        }

        private static void RoosterFeathers(Frame f, Mount m)
        {
            var plume = Hang(f, m, "Rooster", Vector3.zero, new Vector3(-15, 0, 10f * m.Side));
            var colors = new[] { Palette.Hex(0xE2405A), Palette.Hex(0xF2762E), Palette.Hex(0xF2B632) };
            for (int i = 0; i < 3; i++)
            {
                float tilt = (i - 1) * 16f;
                MPill(f, plume, new Vector3((i - 1) * 0.03f, 0.16f, -0.02f * i), new Vector3(0.06f, 0.17f, 0.022f), colors[i], new Vector3(-10 - i * 8, 0, tilt));
            }

            Sway(f, plume.Parent, 6f, 0.7f, 0.4f);
        }

        /// <summary>An overloaded pack: bedroll, pot and pan. It grows the back silhouette; a big sack at the hip when the back is taken.</summary>
        private static void Pack(Frame f, Mount m)
        {
            var canvas = Palette.Hex(0x8A5A36);
            if (m.Slot == Slot.Back)
            {
                MBox(f, m, new Vector3(0, 0.02f, 0.17f), new Vector3(0.5f, 0.56f, 0.3f), canvas);
                MBox(f, m, new Vector3(0, 0.26f, 0.18f), new Vector3(0.52f, 0.12f, 0.32f), Palette.Hex(0x6B4426));
                MBox(f, m, new Vector3(0, -0.04f, 0.33f), new Vector3(0.3f, 0.2f, 0.05f), Palette.Hex(0x6B4426));
                MBall(f, m, new Vector3(0, -0.04f, 0.36f), Vector3.one * 0.05f, Gold, emission: 0.3f);
                MCan(f, m, new Vector3(0, 0.4f, 0.16f), new Vector3(0.2f, 0.32f, 0.2f), Palette.Hex(0x3D7BF2), new Vector3(0, 0, 90));
                for (int s = -1; s <= 1; s += 2) MCan(f, m, new Vector3(0.14f * s, 0.4f, 0.16f), new Vector3(0.21f, 0.02f, 0.21f), Leather, new Vector3(0, 0, 90));
                MBall(f, m, new Vector3(0.3f, 0.08f, 0.17f), new Vector3(0.18f, 0.18f, 0.18f), Iron);
                MCan(f, m, new Vector3(0.3f, 0.16f, 0.17f), new Vector3(0.19f, 0.02f, 0.19f), IronLight);
                MCan(f, m, new Vector3(-0.3f, 0.0f, 0.2f), new Vector3(0.24f, 0.02f, 0.24f), Palette.Hex(0x3A3F48), new Vector3(0, 0, 90));
                MBox(f, m, new Vector3(-0.31f, 0.18f, 0.2f), new Vector3(0.025f, 0.16f, 0.03f), Wood);
                return;
            }

            MBall(f, m, new Vector3(0, -0.1f, 0.16f), new Vector3(0.42f, 0.38f, 0.3f), Burlap);
            MCan(f, m, new Vector3(0, 0.08f, 0.16f), new Vector3(0.13f, 0.06f, 0.13f), Palette.Hex(0xA8864F));
            MBox(f, m, new Vector3(0.05f, 0.16f, 0.16f), new Vector3(0.025f, 0.18f, 0.025f), Wood, new Vector3(0, 0, -16));
            MBall(f, m, new Vector3(0.08f, 0.25f, 0.16f), new Vector3(0.07f, 0.04f, 0.07f), IronLight);
        }

        private static void Epaulettes(Frame f, Mount m)
        {
            if (m.Slot == Slot.ShoulderPads)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    var arm = s > 0 ? f.WeaponArm : f.OffArm;
                    float top = f.Spec.HeroClass == HeroClassId.Knight ? 0.2f : 0.08f;
                    var at = At(Slot.ShoulderPads, arm, new Vector3(0.04f * s, top, 0), Vector3.zero, s, 1.3f);
                    MCan(f, at, Vector3.zero, new Vector3(0.24f, 0.03f, 0.26f), Gold, new Vector3(0, 0, -14f * s), 0.35f);
                    MBall(f, at, new Vector3(0, 0.02f, 0), new Vector3(0.1f, 0.05f, 0.1f), f.Crest, emission: 0.2f);
                    for (int i = 0; i < 7; i++)
                    {
                        float a = (-90f + i * 30f) * Mathf.Deg2Rad;
                        MPill(f, at, new Vector3(Mathf.Cos(a) * 0.11f * s + 0.02f * s, -0.05f, Mathf.Sin(a) * 0.12f), new Vector3(0.025f, 0.05f, 0.025f), Gold, default, 0.3f);
                    }
                }

                return;
            }

            // A huge rosette on the chest.
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f;
                MBall(f, m, new Vector3(Mathf.Cos(a * Mathf.Deg2Rad) * 0.05f, Mathf.Sin(a * Mathf.Deg2Rad) * 0.05f, 0), new Vector3(0.06f, 0.06f, 0.02f), f.Crest);
            }

            MBall(f, m, new Vector3(0, 0, 0.01f), new Vector3(0.07f, 0.07f, 0.03f), Gold, emission: 0.6f);
            for (int s = -1; s <= 1; s += 2) MBox(f, m, new Vector3(0.025f * s, -0.11f, 0), new Vector3(0.04f, 0.12f, 0.01f), f.Crest, new Vector3(0, 0, 10f * s));
        }

        private static void Flower(Frame f, Mount m)
        {
            var petal = Palette.Hex(0xF06BA8);
            var at = m;
            if (m.Slot == Slot.HeadSide)
            {
                at.Origin = f.Gear == Headgear.Helmet ? new Vector3(m.Side * 0.33f, 0.1f, -0.02f) : new Vector3(m.Side * 0.25f, 0.19f, -0.06f);
                at.Turn = Quaternion.Euler(0, 90f * m.Side, 0);
            }
            else
            {
                at.Scale = AccessoryScale;
            }
            for (int i = 0; i < 5; i++)
            {
                float a = i * 72f * Mathf.Deg2Rad;
                MBall(f, at, new Vector3(Mathf.Cos(a) * 0.05f, Mathf.Sin(a) * 0.05f, 0), new Vector3(0.07f, 0.07f, 0.03f), petal, emission: 0.2f);
            }

            MBall(f, at, Vector3.zero, Vector3.one * 0.045f, Palette.Hex(0xFFD23F), emission: 0.4f);
            MBall(f, at, new Vector3(0, -0.06f, -0.02f), new Vector3(0.05f, 0.025f, 0.08f), Leaf, new Vector3(30, 0, 0));
        }
    }
}
