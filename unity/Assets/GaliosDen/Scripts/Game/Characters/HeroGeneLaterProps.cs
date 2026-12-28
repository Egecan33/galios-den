using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// The props of the later genes (Thick Skull to Topsy-Turvy) and of
    /// their four combos. Built from the same mounts and shapes as the rest
    /// (<see cref="HeroModelFactory"/>, HeroGeneProps.cs), and kept small:
    /// nothing here stands higher over the head than a feather.
    /// </summary>
    public sealed partial class HeroModelFactory
    {
        /// <summary>
        /// Thick Skull: a dented cooking pot worn as a helm. A helmeted heir
        /// gets the pot's knob and dent on the helmet; with the crown taken
        /// the pot hangs from the belt.
        /// </summary>
        private static void PotHelm(Frame f, Mount m)
        {
            if (m.Slot != Slot.Crown)
            {
                var pot = Hang(f, m, "Pot", new Vector3(0, -0.04f, 0.06f));
                MBox(f, pot, new Vector3(0, -0.03f, 0), new Vector3(0.02f, 0.08f, 0.02f), LeatherDark);
                MBall(f, pot, new Vector3(0, -0.15f, 0), new Vector3(0.24f, 0.2f, 0.24f), IronLight);
                MRing(f, pot, new Vector3(0, -0.09f, 0), new Vector3(0.26f, 0.3f, 0.26f), Iron);
                MBall(f, pot, new Vector3(0.06f, -0.17f, 0.09f), new Vector3(0.1f, 0.08f, 0.05f), Iron);
                Sway(f, pot.Parent, 5f, 0.7f, 0.7f);
                return;
            }

            if (f.Gear == Headgear.Helmet)
            {
                MCan(f, m, new Vector3(0, 0.02f, 0), new Vector3(0.09f, 0.03f, 0.09f), Iron);
                MBall(f, m, new Vector3(0.14f, -0.05f, -0.14f), new Vector3(0.2f, 0.12f, 0.14f), Iron);
                return;
            }

            MBall(f, m, new Vector3(0, -0.03f, 0), new Vector3(0.62f, 0.44f, 0.62f), IronLight);
            MRing(f, m, new Vector3(0, -0.1f, 0), new Vector3(0.66f, 0.3f, 0.66f), Iron);
            // The dent, on the side the fight camera sees.
            MBall(f, m, new Vector3(0.17f, 0.09f, -0.17f), new Vector3(0.2f, 0.14f, 0.12f), Iron);
            MCan(f, m, new Vector3(0, 0.2f, 0), new Vector3(0.08f, 0.03f, 0.08f), Iron);
        }

        /// <summary>Hiccups: a string of bubbles rising beside the head, the last one the "hic".</summary>
        private static void HicBubble(Frame f, Mount m)
        {
            var hic = Hang(f, m, "Hic", new Vector3(0.08f * m.Side, -0.12f, 0));
            var c = Palette.Hex(0x93BEDC);
            MBall(f, hic, Vector3.zero, Vector3.one * 0.05f, c, emission: 0.7f);
            MBall(f, hic, new Vector3(0.05f, 0.08f, 0), Vector3.one * 0.08f, c, emission: 0.7f);
            MBall(f, hic, new Vector3(0, 0.2f, 0), Vector3.one * 0.13f, c, emission: 0.7f);
            MBall(f, hic, new Vector3(-0.03f, 0.23f, -0.045f), Vector3.one * 0.045f, Palette.Hex(0xE4F2F8), emission: 0.4f);
            Float(f, hic.Parent);
        }

        /// <summary>Sleepwalker: a blue nightcap with a wool bobble that swings. Under a helmet only the tassel shows.</summary>
        private static void Nightcap(Frame f, Mount m)
        {
            var blue = Palette.Hex(0x6F8FD8);
            if (m.Slot != Slot.Crown || f.Gear == Headgear.Helmet)
            {
                var tassel = Hang(f, m, "Tassel", new Vector3(m.Slot == Slot.Crown ? 0.2f * m.Side : 0f, 0, -0.05f), new Vector3(0, 0, -18f * m.Side));
                MBox(f, tassel, new Vector3(0, -0.1f, 0), new Vector3(0.05f, 0.2f, 0.03f), blue);
                MBall(f, tassel, new Vector3(0, -0.22f, 0), Vector3.one * 0.1f, Wool);
                Sway(f, tassel.Parent, 10f, 0.8f, 0.8f);
                return;
            }

            MBall(f, m, new Vector3(0, -0.04f, 0), new Vector3(0.58f, 0.3f, 0.58f), blue);
            MRing(f, m, new Vector3(0, -0.1f, 0), new Vector3(0.6f, 0.45f, 0.6f), Wool);
            var tail = Hang(f, m, "Nightcap", new Vector3(0, 0.06f, -0.04f), new Vector3(-30, 0, 24f * m.Side));
            MCone(f, tail, new Vector3(0, 0.12f, 0), new Vector3(0.3f, 0.34f, 0.3f), blue);
            MBall(f, tail, new Vector3(0, 0.3f, 0), Vector3.one * 0.11f, Wool);
            Sway(f, tail.Parent, 12f, 0.7f, 0.9f);
        }

        /// <summary>Pacifist: one white feather, in the hair or pinned to the chest.</summary>
        private static void WhiteFeather(Frame f, Mount m)
        {
            bool chest = m.Slot == Slot.Chest;
            var quill = Hang(f, m, "WhiteFeather", chest ? new Vector3(0.1f * m.Side, 0.02f, 0.03f) : Vector3.zero,
                chest ? new Vector3(0, 0, -20f * m.Side) : new Vector3(-14, 0, 12f * m.Side));
            float len = chest ? 0.12f : 0.2f;
            MPill(f, quill, new Vector3(0, len, 0), new Vector3(chest ? 0.07f : 0.1f, len, 0.03f), Wool, emission: 0.25f);
            MBox(f, quill, new Vector3(0, len, 0.002f), new Vector3(0.012f, len * 1.9f, 0.034f), Palette.Hex(0xCFC8BC));
            MCan(f, quill, Vector3.zero, new Vector3(0.02f, 0.05f, 0.02f), Ivory);
            if (!chest) Sway(f, quill.Parent, 6f, 0.6f, 0.4f);
        }

        /// <summary>Night Owl: a broad barred owl feather.</summary>
        private static void OwlFeather(Frame f, Mount m)
        {
            var quill = Hang(f, m, "OwlFeather", Vector3.zero, new Vector3(-10, 0, (m.Slot == Slot.Crown ? 4f : 16f) * m.Side));
            var brown = Palette.Hex(0x7A5636);
            var cream = Palette.Hex(0xE9D9B4);
            MPill(f, quill, new Vector3(0, 0.16f, 0), new Vector3(0.13f, 0.16f, 0.03f), brown);
            MBox(f, quill, new Vector3(0, 0.1f, 0), new Vector3(0.12f, 0.022f, 0.035f), cream, new Vector3(0, 0, 14));
            MBox(f, quill, new Vector3(0, 0.2f, 0), new Vector3(0.11f, 0.022f, 0.035f), cream, new Vector3(0, 0, 14));
            MBall(f, quill, new Vector3(0, 0.3f, 0), new Vector3(0.07f, 0.07f, 0.03f), cream);
            Sway(f, quill.Parent, 5f, 0.6f, 0.4f);
        }

        /// <summary>Fanged: two small fangs under the lip.</summary>
        private static void Fangs(Frame f, Mount m)
        {
            var h = f.Head;
            float z = f.BeardStyle >= BeardStyle.Full ? 0.27f : 0.235f;
            for (int s = -1; s <= 1; s += 2)
                f.Kit.Cone(h, new Vector3(0.05f * s, -0.085f, z), new Vector3(0.032f, 0.07f, 0.032f), Glow(Ivory, 0.3f), new Vector3(180, 0, 0), 0.3f);
        }

        /// <summary>A die with the pips the fight camera can see.</summary>
        private static void Die(Frame f, Mount m, Vector3 at, float size, Vector3 euler, Color body, Color pip, float emission = 0f)
        {
            MBox(f, m, at, Vector3.one * size, body, euler, emission);
            var turn = Quaternion.Euler(euler);
            for (int i = -1; i <= 1; i++)
                MBall(f, m, at + turn * new Vector3(i * size * 0.26f, i * size * 0.26f, -size * 0.5f), Vector3.one * size * 0.18f, pip);
            MBall(f, m, at + turn * new Vector3(0, size * 0.5f, 0), Vector3.one * size * 0.2f, pip);
            MBall(f, m, at + turn * new Vector3(0, 0, size * 0.5f), Vector3.one * size * 0.2f, pip);
        }

        /// <summary>Gambler: a pair of bone dice on a cord at the belt.</summary>
        private static void BeltDice(Frame f, Mount m)
        {
            var dice = Hang(f, m, "Dice", new Vector3(0, -0.02f, 0.06f));
            MBox(f, dice, new Vector3(0, -0.07f, 0), new Vector3(0.014f, 0.14f, 0.014f), LeatherDark);
            Die(f, dice, new Vector3(-0.03f, -0.2f, 0), 0.12f, new Vector3(8, 20, 10), Ivory, Ink);
            Die(f, dice, new Vector3(0.06f, -0.3f, 0.02f), 0.1f, new Vector3(-12, -30, 24), Ivory, Ink);
            Sway(f, dice.Parent, 7f, 0.9f, 0.8f);
        }

        /// <summary>Loudmouth: a brass horn hung bell-down from the belt.</summary>
        private static void BeltHorn(Frame f, Mount m)
        {
            var brass = Palette.Hex(0xD9A441);
            var horn = Hang(f, m, "Horn", new Vector3(0, -0.02f, 0.06f), new Vector3(0, 0, 14f * m.Side));
            MBox(f, horn, new Vector3(0, -0.05f, 0), new Vector3(0.016f, 0.1f, 0.016f), LeatherDark);
            MCone(f, horn, new Vector3(0, -0.24f, 0), new Vector3(0.18f, 0.3f, 0.18f), brass, default, 0.3f);
            MRing(f, horn, new Vector3(0, -0.39f, 0), new Vector3(0.2f, 0.4f, 0.2f), Palette.Hex(0x9C7128));
            MCan(f, horn, new Vector3(0, -0.09f, 0), new Vector3(0.035f, 0.03f, 0.035f), Ivory);
            Sway(f, horn.Parent, 6f, 0.8f, 0.7f);
        }

        /// <summary>Word-Blind: the Bookworm's book, strapped on the wrong way up.</summary>
        private static void UpsideDownBook(Frame f, Mount m)
        {
            var book = Hang(f, m, "UpsideDownBook", new Vector3(0, -0.3f, 0), new Vector3(0, 0, 180));
            Book(f, book);
            Sway(f, book.Parent, 4f, 0.7f, 0.6f);
        }

        /// <summary>Topsy-Turvy: the hair stands straight up, as if the floor were the ceiling.</summary>
        private static void HairOnEnd(Frame f, Mount m)
        {
            MCone(f, m, new Vector3(0, 0.1f, 0), new Vector3(0.09f, 0.3f, 0.09f), f.Hair);
            for (int i = 0; i < 4; i++)
            {
                float a = (45f + i * 90f) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                MCone(f, m, dir * 0.1f + new Vector3(0, 0.06f, 0), new Vector3(0.08f, 0.24f, 0.08f), f.Hair, new Vector3(dir.z * 22f, 0, -dir.x * 22f));
            }
        }

        // ---------- Combos ----------

        /// <summary>Dreamwalker: a night lantern at the belt, burning pale blue.</summary>
        private static void NightLantern(Frame f, Mount m)
        {
            var lantern = Hang(f, m, "NightLantern", new Vector3(0, -0.02f, 0.06f));
            MBox(f, lantern, new Vector3(0, -0.06f, 0), new Vector3(0.014f, 0.12f, 0.014f), Iron);
            MCan(f, lantern, new Vector3(0, -0.13f, 0), new Vector3(0.12f, 0.012f, 0.12f), Iron);
            MBall(f, lantern, new Vector3(0, -0.21f, 0), new Vector3(0.11f, 0.14f, 0.11f), Palette.Hex(0xBFD0FF), emission: 1.6f);
            MCan(f, lantern, new Vector3(0, -0.29f, 0), new Vector3(0.12f, 0.012f, 0.12f), Iron);
            Sway(f, lantern.Parent, 8f, 0.8f, 0.8f);
        }

        /// <summary>Blood Feud: a red rag knotted round the weapon arm (or the belt), its ends flying.</summary>
        private static void FeudBand(Frame f, Mount m)
        {
            var red = Palette.Hex(0xC8303A);
            bool arm = m.Slot == Slot.Arm;
            if (arm) MRing(f, m, Vector3.zero, new Vector3(f.ArmT * 1.3f, 0.6f, f.ArmT * 1.3f), red);
            var tails = Hang(f, m, "FeudBand", arm ? new Vector3(f.ArmT * 0.64f, 0, 0) : new Vector3(0, -0.02f, 0.06f), new Vector3(0, 0, arm ? 30 : 0));
            MBall(f, tails, Vector3.zero, Vector3.one * 0.08f, red);
            for (int s = -1; s <= 1; s += 2)
                MBox(f, tails, new Vector3(0.035f * s, -0.15f, 0), new Vector3(0.06f, 0.3f, 0.015f), s > 0 ? red : Palette.Hex(0x8E1F2A), new Vector3(0, 0, 10f * s));
            Sway(f, tails.Parent, 9f, 0.9f, 0.8f);
        }

        /// <summary>High Roller: a gold die turning over the head.</summary>
        private static void LuckyDie(Frame f, Mount m)
        {
            var die = Hang(f, m, "LuckyDie", new Vector3(0, -0.06f, 0), new Vector3(20, 30, 12));
            Die(f, die, Vector3.zero, 0.15f, Vector3.zero, Gold, Ink, 0.6f);
            Float(f, die.Parent);
        }

        /// <summary>Saint: a thin gold ring over the head.</summary>
        private static void SaintRing(Frame f, Mount m)
        {
            var ring = Hang(f, m, "SaintRing", new Vector3(0, -0.14f, 0), new Vector3(-12, 0, 0));
            MRing(f, ring, Vector3.zero, new Vector3(0.36f, 0.42f, 0.36f), Palette.Hex(0xFFF2B0), default, 1.6f);
            Float(f, ring.Parent);
        }
    }
}
