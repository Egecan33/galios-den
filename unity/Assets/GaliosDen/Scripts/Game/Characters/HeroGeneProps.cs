using GaliosDen.Core.Lineage;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// The props genes and combos hang on an heir. Each builder takes a
    /// <see cref="Mount"/> (a slot's pivot, origin and turn), so the same
    /// prop works wherever the composition put it; a few draw a different
    /// version in their fallback slot (a nightcap becomes a pillow on the
    /// belt). Props are drawn larger than life so they read from the fight
    /// camera at phone size.
    /// </summary>
    public sealed partial class HeroModelFactory
    {
        private static readonly Color Iron = Palette.Hex(0x5D6470);
        private static readonly Color IronLight = Palette.Hex(0x8A93A6);
        private static readonly Color Stone = Palette.Hex(0x8E8B9A);
        private static readonly Color StoneLight = Palette.Hex(0xB9B6C6);
        private static readonly Color Ember = Palette.Hex(0xFF8A2A);
        private static readonly Color Curse = Palette.Hex(0x9B4FD0);
        private static readonly Color Leaf = Palette.Hex(0x58C24A);
        private static readonly Color LeafDark = Palette.Hex(0x2E8A3A);
        private static readonly Color Wool = Palette.Hex(0xF2F0EA);
        private static readonly Color Crystal = Palette.Hex(0xBDEBFF);
        private static readonly Color RatFur = Palette.Hex(0x9A8E86);
        private static readonly Color RatLight = Palette.Hex(0xD8CCC2);
        private static readonly Color Pink = Palette.Hex(0xF2A0B0);
        private static readonly Color Ink = Palette.Hex(0x221A22);
        private static readonly Color Burlap = Palette.Hex(0xC9A66B);
        private static readonly Color Lamp = Palette.Hex(0xFFC870);
        private static readonly Color Flame = Palette.Hex(0xFFB040);
        private static readonly Color Silver = Palette.Hex(0xD9DEE8);
        private static readonly Color Spectral = Palette.Hex(0x7FE8FF);
        private static readonly Color Straw = Palette.Hex(0xE8C878);

        private static void MArc(Frame f, Mount m, Vector3 centre, Vector2 radius, float from, float to, int segments, Vector2 thickness, Color c, Vector3 euler = default) =>
            f.Kit.Arc(m.Parent, MP(m, centre), radius * m.Scale, from, to, segments, thickness * m.Scale, c, ME(m, euler));

        // ---------- Gifts ----------

        /// <summary>Eagle Eye: two long striped hawk feathers standing out of the headgear.</summary>
        private static void HawkFeathers(Frame f, Mount m)
        {
            var quill = Hang(f, m, "Feather", Vector3.zero, new Vector3(-12, 0, 10f * m.Side));
            var brown = Palette.Hex(0x8A5A2E);
            var bar = Palette.Hex(0x4B2F22);
            var cream = Palette.Hex(0xF1E2C0);
            for (int j = 0; j < 2; j++)
            {
                float tilt = j == 0 ? 0f : -24f * m.Side;
                float len = j == 0 ? 0.26f : 0.2f;
                var at = new Vector3(j * 0.04f * m.Side, 0, -j * 0.03f);
                var turn = Quaternion.Euler(0, 0, tilt);
                MPill(f, quill, at + turn * new Vector3(0, len, 0), new Vector3(0.1f, len, 0.03f), j == 0 ? brown : cream, new Vector3(0, 0, tilt));
                for (int i = 0; i < 4; i++)
                {
                    MBox(f, quill, at + turn * new Vector3(0, 0.1f + i * 0.09f * len / 0.26f, 0), new Vector3(0.095f, 0.02f, 0.035f), bar, new Vector3(0, 0, tilt + 18));
                }

                MBall(f, quill, at + turn * new Vector3(0, len * 2f - 0.02f, 0), new Vector3(0.06f, 0.08f, 0.03f), j == 0 ? cream : brown);
            }

            MCan(f, quill, Vector3.zero, new Vector3(0.02f, 0.06f, 0.02f), cream);
            Sway(f, quill.Parent, 5f, 0.6f, 0.35f);
        }

        /// <summary>Eagle Eye: a falconer's gauntlet up the off forearm.</summary>
        private static void FalconerGlove(Frame f, Mount m)
        {
            var hide = Palette.Hex(0xA8743F);
            float r = f.ArmT * 1.7f;
            MCone(f, m, new Vector3(0, 0.08f, 0), new Vector3(r, 0.22f, r), hide);
            MRing(f, m, new Vector3(0, 0.17f, 0), new Vector3(r * 1.05f, 0.3f, r * 1.05f), LeatherDark);
            for (int i = 0; i < 5; i++)
            {
                float a = (i / 5f) * Mathf.PI * 2f;
                MBox(f, m, new Vector3(Mathf.Cos(a) * r * 0.5f, 0.2f, Mathf.Sin(a) * r * 0.5f), new Vector3(0.025f, 0.07f, 0.02f), hide, new Vector3(0, -a * Mathf.Rad2Deg, 0));
            }
        }

        /// <summary>Iron Gut: a pewter tankard on the belt.</summary>
        private static void Tankard(Frame f, Mount m)
        {
            var mug = Hang(f, m, "Tankard", new Vector3(0, -0.02f, 0.05f));
            MCan(f, mug, new Vector3(0, -0.13f, 0.03f), new Vector3(0.15f, 0.1f, 0.15f), IronLight);
            MRing(f, mug, new Vector3(0, -0.06f, 0.03f), new Vector3(0.16f, 0.3f, 0.16f), Iron);
            MRing(f, mug, new Vector3(0, -0.2f, 0.03f), new Vector3(0.16f, 0.3f, 0.16f), Iron);
            MBall(f, mug, new Vector3(0, -0.03f, 0.03f), new Vector3(0.15f, 0.06f, 0.15f), Wool);
            MRing(f, mug, new Vector3(0.09f, -0.13f, 0.03f), new Vector3(0.1f, 0.3f, 0.1f), Iron, new Vector3(90, 90, 0));
            Sway(f, mug.Parent, 4f, 0.7f, 0.7f);
        }

        /// <summary>Lucky: a big four-leaf clover stuck in the headgear, or hanging gold on the belt.</summary>
        private static void CloverSprig(Frame f, Mount m)
        {
            bool head = m.Slot == Slot.HeadSide;
            var charm = Hang(f, m, "Clover", Vector3.zero, head ? new Vector3(-10, 0, 6f * m.Side) : Vector3.zero);
            float dir = head ? 1f : -1f;
            var stem = head ? LeafDark : Gold;
            MBox(f, charm, new Vector3(0, 0.12f * dir, 0), new Vector3(0.02f, 0.24f, 0.02f), stem, new Vector3(0, 0, 6), head ? 0f : 0.3f);
            var top = new Vector3(0, 0.26f * dir, 0.01f);
            for (int i = 0; i < 4; i++)
            {
                float a = (45f + i * 90f) * Mathf.Deg2Rad;
                MBall(f, charm, top + new Vector3(Mathf.Cos(a) * 0.055f, Mathf.Sin(a) * 0.055f, 0), new Vector3(0.1f, 0.1f, 0.03f), Leaf, emission: 0.45f);
            }

            MBall(f, charm, top + new Vector3(0, 0, 0.01f), Vector3.one * 0.03f, Gold, emission: 0.8f);
            Sway(f, charm.Parent, 6f, 0.8f, 0.7f);
        }

        /// <summary>Lucky: an iron horseshoe, ends up, hung for luck.</summary>
        private static void Horseshoe(Frame f, Mount m)
        {
            MArc(f, m, new Vector3(0, -0.14f, 0.05f), new Vector2(0.1f, 0.11f), 200, 520, 8, new Vector2(0.04f, 0.03f), IronLight);
            for (int i = 0; i < 4; i++)
            {
                float a = (230f + i * 27f) * Mathf.Deg2Rad;
                MBall(f, m, new Vector3(Mathf.Cos(a) * 0.1f, -0.14f + Mathf.Sin(a) * 0.11f, 0.07f), Vector3.one * 0.022f, Gold, emission: 0.4f);
            }
        }

        /// <summary>Stonehide: boulders grown out of the shoulders, the biggest thing on its back; a ridge down the spine when the shoulders are taken.</summary>
        private static void StoneCrags(Frame f, Mount m)
        {
            if (m.Slot == Slot.Back)
            {
                for (int i = 0; i < 3; i++)
                {
                    MBox(f, m, new Vector3(0.02f * (i - 1), 0.22f - i * 0.2f, 0.06f), new Vector3(0.22f - i * 0.03f, 0.18f, 0.16f), i % 2 == 0 ? Stone : StoneLight, new Vector3(10, 25f * (i - 1), 30f));
                }

                return;
            }

            for (int s = -1; s <= 1; s += 2)
            {
                var at = ShoulderTop(f, s, 0f);
                MBox(f, at, new Vector3(0, 0.06f, -0.02f), new Vector3(0.26f, 0.2f, 0.28f), Stone, new Vector3(14, 30f * s, 18f * s));
                MBox(f, at, new Vector3(-0.08f * s, 0.16f, -0.08f), new Vector3(0.17f, 0.17f, 0.16f), StoneLight, new Vector3(-12, 20f * s, -24f * s));
                MBox(f, at, new Vector3(0.08f * s, 0.12f, 0.06f), new Vector3(0.12f, 0.13f, 0.12f), Stone, new Vector3(30, 0, 40f * s));
            }
        }

        /// <summary>A mount on top of one shoulder, on the body (so the arm swinging does not move it).</summary>
        private static Mount ShoulderTop(Frame f, int side, float lift)
        {
            var m = At(Slot.ShoulderPads, f.Body, new Vector3((f.ShoulderX + 0.02f) * side, f.ShoulderY + ShoulderLift(f) - 0.04f + lift, 0), Vector3.zero, side);
            m.Scale = f.PropScale;
            return m;
        }

        /// <summary>Silver Tongue: a lace ruff round the neck, or a jabot of frills down the chest.</summary>
        private static void Ruff(Frame f, Mount m)
        {
            if (m.Slot == Slot.Neck)
            {
                for (int i = 0; i < 16; i++)
                {
                    float a = i / 16f * Mathf.PI * 2f;
                    var dir = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                    MBall(f, m, dir * 0.29f + new Vector3(0, 0.05f + (i % 2) * 0.02f, 0), new Vector3(0.19f, 0.12f, 0.17f), Wool, new Vector3(0, a * Mathf.Rad2Deg, 0));
                }

                MRing(f, m, new Vector3(0, 0.0f, 0), new Vector3(0.6f, 0.3f, 0.6f), Silver, emission: 0.3f);
                return;
            }

            for (int i = 0; i < 4; i++) MBall(f, m, new Vector3(0.07f, 0.06f - i * 0.07f, 0.02f), new Vector3(0.16f - i * 0.02f, 0.07f, 0.06f), Wool);
        }

        private static void GoldEarring(Frame f, Mount m)
        {
            float x = f.Gear == Headgear.Helmet ? 0.31f : 0.262f;
            MRing(f, m, new Vector3(x, -0.06f, 0), new Vector3(0.09f, 0.35f, 0.09f), Gold, new Vector3(0, 0, 90), 0.6f);
        }

        /// <summary>Lightfoot: big white wings at both ankles, reaching back and up.</summary>
        private static void WingedBoots(Frame f, Mount m)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                var leg = s > 0 ? f.Rig.rightLeg : f.Rig.leftLeg;
                var ankle = At(Slot.Feet, leg, new Vector3(s * f.LegT * 0.72f, -f.Hip + 0.2f, -0.03f), Vector3.zero, s, 1.9f * f.PropScale);
                MCan(f, ankle, new Vector3(-0.02f * s, 0, 0.02f), new Vector3(0.09f, 0.02f, 0.09f), Gold, new Vector3(0, 0, 90), 0.4f);
                for (int i = 0; i < 3; i++)
                {
                    float len = 0.13f - i * 0.025f;
                    MPill(f, ankle, new Vector3(0.012f * s, 0.03f + i * 0.018f, -0.06f - i * 0.012f), new Vector3(0.05f, len, 0.022f),
                        i == 0 ? Palette.Hex(0xF5F2FF) : Palette.Hex(0xCDE9FF), new Vector3(-(52f + i * 18f), 0, -16f * s), 0.35f);
                }
            }
        }

        private static void Book(Frame f, Mount m)
        {
            var cover = Palette.Hex(0x8E3424);
            MBox(f, m, new Vector3(0, -0.15f, 0.05f), new Vector3(0.26f, 0.32f, 0.09f), cover, new Vector3(0, 0, 6));
            MBox(f, m, new Vector3(0.015f, -0.15f, 0.05f), new Vector3(0.24f, 0.3f, 0.095f), Ivory, new Vector3(0, 0, 6));
            MBox(f, m, new Vector3(-0.005f, -0.15f, 0.055f), new Vector3(0.26f, 0.32f, 0.075f), cover, new Vector3(0, 0, 6));
            MBox(f, m, new Vector3(0, -0.15f, 0.1f), new Vector3(0.06f, 0.1f, 0.012f), Gold, new Vector3(0, 0, 6), 0.4f);
            MBox(f, m, new Vector3(0.04f, -0.34f, 0.06f), new Vector3(0.03f, 0.1f, 0.012f), f.Crest, new Vector3(0, 0, 10));
            MBox(f, m, new Vector3(0, -0.04f, 0.05f), new Vector3(0.05f, 0.12f, 0.1f), LeatherDark);
        }

        /// <summary>Bookworm: a long scroll case slung across the back, scrolls poking out over the shoulder.</summary>
        private static void ScrollCase(Frame f, Mount m)
        {
            bool back = m.Slot == Slot.Back;
            var tilt = back ? new Vector3(0, 0, -32f) : new Vector3(0, 0, 90f);
            float len = back ? 0.42f : 0.24f;
            var hide = Palette.Hex(0x6B4426);
            var at = back ? new Vector3(0, 0.12f, 0.1f) : new Vector3(0, -0.08f, 0.08f);
            MCan(f, m, at, new Vector3(0.14f, len, 0.14f), hide, tilt);
            var up = Quaternion.Euler(tilt) * Vector3.up;
            MCan(f, m, at + up * len, new Vector3(0.16f, 0.03f, 0.16f), Gold, tilt, 0.3f);
            MCan(f, m, at - up * len, new Vector3(0.16f, 0.03f, 0.16f), Gold, tilt, 0.3f);
            for (int i = -1; i <= 1; i++)
            {
                MCan(f, m, at + up * (len + 0.08f + i * 0.02f) + new Vector3(i * 0.035f, 0, 0), new Vector3(0.05f, 0.08f, 0.05f), Ivory, tilt + new Vector3(0, 0, i * 10f));
            }
        }

        /// <summary>Perfect Pitch: a golden tuning fork worn on the back, prongs rising past the shoulder.</summary>
        private static void TuningFork(Frame f, Mount m)
        {
            bool back = m.Slot == Slot.Back;
            var turn = Quaternion.Euler(0, 0, back ? -18f : 90f);
            var at = back ? new Vector3(0.06f, 0.0f, 0.08f) : new Vector3(0, -0.06f, 0.08f);
            float scale = back ? 1f : 0.6f;
            var euler = turn.eulerAngles;
            MCan(f, m, at + turn * new Vector3(0, -0.1f, 0) * scale, new Vector3(0.05f, 0.18f, 0.05f) * scale, GoldDark, euler, 0.3f);
            MBall(f, m, at + turn * new Vector3(0, 0.1f, 0) * scale, new Vector3(0.12f, 0.09f, 0.07f) * scale, Gold, euler, 0.5f);
            for (int s = -1; s <= 1; s += 2)
            {
                MBox(f, m, at + turn * new Vector3(0.06f * s, 0.36f, 0) * scale, new Vector3(0.045f, 0.5f, 0.05f) * scale, Gold, euler, 0.6f);
            }
        }

        private static void BellEarrings(Frame f, Mount m)
        {
            float x = f.Gear == Headgear.Helmet ? 0.31f : 0.258f;
            for (int s = -1; s <= 1; s += 2)
            {
                var ear = At(Slot.Ears, f.Head, new Vector3(x * s, -0.01f, -0.01f), Vector3.zero, s, AccessoryScale);
                MRing(f, ear, new Vector3(0, 0.03f, 0), new Vector3(0.04f, 0.3f, 0.04f), Gold, new Vector3(0, 0, 90), 0.4f);
                MCone(f, ear, new Vector3(0, -0.03f, 0), new Vector3(0.08f, 0.08f, 0.08f), Gold, emission: 0.5f);
                MBall(f, ear, new Vector3(0, -0.075f, 0), Vector3.one * 0.03f, GoldDark);
            }
        }

        /// <summary>Beast Friend: a plump rat sitting up on the shoulder, turned to the camera, its long tail down the back.</summary>
        private static void Rat(Frame f, Mount m)
        {
            bool belt = m.Slot != Slot.Shoulder;
            var rat = Hang(f, m, "Pet", belt ? new Vector3(0, 0.05f, 0.1f) : Vector3.zero, new Vector3(0, belt ? 0 : 200, 0));
            MBall(f, rat, new Vector3(0, 0.1f, 0), new Vector3(0.22f, 0.24f, 0.22f), RatFur);
            MBall(f, rat, new Vector3(0, 0.08f, 0.07f), new Vector3(0.14f, 0.16f, 0.09f), RatLight);
            MBall(f, rat, new Vector3(0, 0.26f, 0.04f), new Vector3(0.17f, 0.15f, 0.18f), RatFur);
            MCone(f, rat, new Vector3(0, 0.24f, 0.15f), new Vector3(0.09f, 0.1f, 0.09f), RatFur, new Vector3(90, 0, 0));
            MBall(f, rat, new Vector3(0, 0.24f, 0.2f), Vector3.one * 0.035f, Pink);
            for (int s = -1; s <= 1; s += 2)
            {
                MBall(f, rat, new Vector3(0.085f * s, 0.36f, 0.0f), new Vector3(0.11f, 0.11f, 0.03f), RatFur);
                MBall(f, rat, new Vector3(0.085f * s, 0.36f, 0.012f), new Vector3(0.07f, 0.07f, 0.02f), Pink);
                MBall(f, rat, new Vector3(0.045f * s, 0.29f, 0.11f), new Vector3(0.035f, 0.04f, 0.02f), Ink);
                MBall(f, rat, new Vector3(0.05f * s, 0.3f, 0.118f), Vector3.one * 0.012f, Color.white, emission: 2f);
                MBall(f, rat, new Vector3(0.05f * s, 0.0f, 0.06f), new Vector3(0.06f, 0.05f, 0.08f), Pink);
                MBox(f, rat, new Vector3(0.06f * s, 0.24f, 0.19f), new Vector3(0.08f, 0.005f, 0.005f), Wool, new Vector3(0, 0, 12f * s));
            }

            var tail = Hang(f, rat, "Tail", new Vector3(0, 0.04f, -0.1f), new Vector3(-20, 0, 0));
            for (int i = 0; i < 4; i++) MPill(f, tail, new Vector3(0, -0.07f - i * 0.11f, -0.02f - i * 0.02f), new Vector3(0.04f - i * 0.006f, 0.07f, 0.04f - i * 0.006f), Pink, new Vector3(-10 - i * 6, 0, 0));
            Sway(f, rat.Parent, 2.5f, 0.5f, 0.4f);
            Sway(f, tail.Parent, 9f, 0.9f, 0.6f);
        }

        /// <summary>Prodigy: a gold star that floats over the head and spins, or a medal on the chest.</summary>
        private static void Star(Frame f, Mount m)
        {
            bool floating = m.Slot == Slot.Above;
            var star = floating ? Hang(f, m, "Star", Vector3.zero) : m;
            if (!floating)
            {
                MBox(f, m, new Vector3(0, 0.06f, 0), new Vector3(0.08f, 0.14f, 0.015f), f.Crest);
                star.Scale = 0.6f * m.Scale;
                star.Origin = MP(m, new Vector3(0, -0.03f, 0.02f));
            }

            for (int i = 0; i < 5; i++)
            {
                float a = 90f + i * 72f;
                var dir = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad), 0);
                MCone(f, star, dir * 0.09f, new Vector3(0.1f, 0.13f, 0.06f), Gold, new Vector3(0, 0, a - 90f), 1f);
            }

            MBall(f, star, Vector3.zero, new Vector3(0.13f, 0.13f, 0.07f), Gold, emission: 1.2f);
            if (floating) Float(f, star.Parent);
        }

        /// <summary>Echo Blade: a ghostly sword floating behind the back, or sheathed glowing at the belt.</summary>
        private static void SpectralBlade(Frame f, Mount m)
        {
            bool back = m.Slot == Slot.Back;
            var blade = Hang(f, m, "Blade", back ? new Vector3(0, 0.05f, 0.18f) : new Vector3(0, -0.05f, 0.08f), new Vector3(0, 0, back ? 150f : 100f));
            MBox(f, blade, new Vector3(0, 0.45f, 0), new Vector3(0.09f, 0.7f, 0.03f), Spectral, emission: 1.6f);
            MCone(f, blade, new Vector3(0, 0.84f, 0), new Vector3(0.09f, 0.1f, 0.03f), Spectral, emission: 1.6f);
            MBox(f, blade, new Vector3(0, 0.08f, 0), new Vector3(0.28f, 0.05f, 0.06f), Palette.Hex(0x3FB8D8), emission: 1f);
            MCan(f, blade, new Vector3(0, -0.04f, 0), new Vector3(0.05f, 0.1f, 0.05f), Palette.Hex(0x2A6A88));
            MBall(f, blade, new Vector3(0, -0.15f, 0), Vector3.one * 0.07f, Spectral, emission: 1.6f);
            if (back) Float(f, blade.Parent);
        }

        /// <summary>Steady Hands: flared gauntlets with studded cuffs.</summary>
        private static void Gauntlets(Frame f, Mount m)
        {
            var hide = Palette.Hex(0x7A5034);
            for (int s = -1; s <= 1; s += 2)
            {
                var hand = s > 0 ? f.WeaponHand : f.OffHand;
                float r = f.HandSize * f.T.Hands * 2f;
                f.Kit.Cone(hand, new Vector3(0, 0.14f, 0), new Vector3(r, 0.2f, r), hide, new Vector3(180, 0, 0));
                f.Kit.Ring(hand, new Vector3(0, 0.23f, 0), new Vector3(r * 1.02f, 0.4f, r * 1.02f), Gold, emission: 0.35f);
                for (int i = 0; i < 4; i++)
                {
                    float a = (i / 4f) * Mathf.PI * 2f + 0.4f;
                    f.Kit.Ball(hand, new Vector3(Mathf.Cos(a) * r * 0.42f, 0.13f, Mathf.Sin(a) * r * 0.42f), Vector3.one * 0.03f, Steel, emission: 0.3f);
                }
            }
        }

        /// <summary>Stubborn: a headband (round the helmet too) with two long tails that stream out behind.</summary>
        private static void Headband(Frame f, Mount m)
        {
            bool head = m.Slot == Slot.Forehead;
            float radius = head ? (f.Gear == Headgear.Helmet ? 0.64f : f.Gear == Headgear.Hat ? 0.56f : 0.55f) : f.ArmT * 1.25f;
            MRing(f, m, Vector3.zero, new Vector3(radius, head ? 0.5f : 0.5f, radius), f.Crest, new Vector3(head ? -8 : 0, 0, 0));
            var back = head ? new Vector3(0, -0.02f, -radius * 0.5f) : new Vector3(f.ArmT * 0.62f, 0, 0);
            MBall(f, m, back, Vector3.one * 0.09f, f.Crest);
            var tails = Hang(f, m, "BandTails", back, head ? new Vector3(-35, 0, 0) : new Vector3(0, 0, 30));
            for (int s = -1; s <= 1; s += 2)
            {
                MBox(f, tails, new Vector3(0.04f * s, -0.18f, -0.01f), new Vector3(0.07f, 0.38f, 0.015f), f.Crest, new Vector3(0, 0, 12f * s));
                MBox(f, tails, new Vector3(0.07f * s, -0.37f, -0.01f), new Vector3(0.07f, 0.04f, 0.02f), f.CrestDark, new Vector3(0, 0, 12f * s));
            }

            Sway(f, tails.Parent, 9f, 0.9f, 0.8f);
        }

        // ---------- Burdens ----------

        private static void Earmuffs(Frame f, Mount m)
        {
            var muff = Palette.Hex(0xF2A7C6);
            float x = f.Gear == Headgear.Helmet ? 0.34f : 0.28f;
            for (int s = -1; s <= 1; s += 2)
            {
                f.Kit.Ball(f.Head, new Vector3(x * s, 0.1f, -0.01f), new Vector3(0.18f, 0.27f, 0.26f), muff);
                f.Kit.Ball(f.Head, new Vector3((x + 0.07f) * s, 0.1f, -0.01f), new Vector3(0.07f, 0.18f, 0.18f), Wool);
            }

            float top = Mathf.Max(f.HeadTop, 0.42f) - 0.05f;
            f.Kit.Arc(f.Head, new Vector3(0, 0.1f, -0.01f), new Vector2(x, top), 0, 180, 9, new Vector2(0.04f, 0.06f), IronLight);
        }

        /// <summary>Night-Blind: a lit candle strapped to the top of the head, wax running down.</summary>
        private static void CandleLamp(Frame f, Mount m)
        {
            bool crown = m.Slot == Slot.Crown;
            var at = crown ? m : m;
            if (!crown) at.Origin = MP(m, new Vector3(0, 0.02f, 0.2f));
            MCan(f, at, new Vector3(0, 0.0f, 0), new Vector3(0.18f, 0.02f, 0.18f), Gold, emission: 0.3f);
            MCan(f, at, new Vector3(0, 0.12f, 0), new Vector3(0.08f, 0.12f, 0.08f), Ivory);
            for (int i = 0; i < 3; i++) MPill(f, at, new Vector3(Mathf.Cos(i * 2.1f) * 0.04f, 0.15f - i * 0.03f, Mathf.Sin(i * 2.1f) * 0.04f), new Vector3(0.025f, 0.05f, 0.025f), Ivory);
            MCone(f, at, new Vector3(0, 0.3f, 0), new Vector3(0.07f, 0.13f, 0.07f), Flame, emission: 3f);
            MBall(f, at, new Vector3(0, 0.27f, 0), new Vector3(0.05f, 0.07f, 0.05f), Color.white, emission: 3f);
            AddFx(f, new FxEmitter
            {
                Anchor = at.Parent, Offset = MP(at, new Vector3(0, 0.36f, 0)), Spread = new Vector3(0.01f, 0.01f, 0.01f),
                Velocity = new Vector3(0, 0.35f, 0), Jitter = new Vector3(0.04f, 0.1f, 0.04f), Color = new Color(1f, 0.75f, 0.35f, 0.9f),
                Size = 0.06f, Life = 0.5f, Rate = 5f, Glow = true,
            });
            f.LampAt = at.Parent;
        }

        /// <summary>Night-Blind: a hanging lantern. Its glass flickers and casts a halo (see Extras).</summary>
        private static void Lantern(Frame f, Mount m)
        {
            var lamp = Hang(f, m, "Lantern", new Vector3(0, -0.02f, 0.05f));
            var glass = f.LampColor;
            MCan(f, lamp, new Vector3(0, -0.04f, 0), new Vector3(0.012f, 0.04f, 0.012f), Iron);
            MRing(f, lamp, new Vector3(0, -0.07f, 0), new Vector3(0.05f, 0.3f, 0.05f), Iron, new Vector3(0, 0, 90));
            MCone(f, lamp, new Vector3(0, -0.12f, 0), new Vector3(0.16f, 0.08f, 0.16f), Iron);
            MCan(f, lamp, new Vector3(0, -0.23f, 0), new Vector3(0.13f, 0.09f, 0.13f), glass, emission: 1.6f);
            MBall(f, lamp, new Vector3(0, -0.23f, 0), new Vector3(0.06f, 0.09f, 0.06f), Color.white, emission: 3f);
            for (int i = 0; i < 4; i++)
            {
                float a = (45f + i * 90f) * Mathf.Deg2Rad;
                MBox(f, lamp, new Vector3(Mathf.Cos(a) * 0.066f, -0.23f, Mathf.Sin(a) * 0.066f), new Vector3(0.018f, 0.19f, 0.018f), Iron);
            }

            MCan(f, lamp, new Vector3(0, -0.33f, 0), new Vector3(0.16f, 0.02f, 0.16f), Iron);
            Sway(f, lamp.Parent, 5f, 0.7f, 0.8f);
            f.Lantern = lamp.Parent;
        }

        /// <summary>Butterfingers: the bandages (drawn with the hands) trail loose ends.</summary>
        private static void Mitts(Frame f, Mount m)
        {
            var wrap = Palette.Hex(0xEFE8D8);
            for (int s = -1; s <= 1; s += 2)
            {
                var hand = s > 0 ? f.WeaponHand : f.OffHand;
                float r = f.HandSize * f.T.Hands;
                f.Kit.Box(hand, new Vector3(-0.04f, -r * 0.6f, -0.05f), new Vector3(0.04f, 0.16f, 0.012f), wrap, new Vector3(0, 0, 18));
                f.Kit.Box(hand, new Vector3(0.03f, -r * 0.7f, -0.04f), new Vector3(0.035f, 0.12f, 0.012f), wrap, new Vector3(0, 0, -12));
                f.Kit.Ring(hand, new Vector3(0, r * 0.62f, 0), new Vector3(r * 0.95f, 0.5f, r * 0.95f), wrap);
            }
        }

        /// <summary>Butterfingers: a cracked flask that drips.</summary>
        private static void CrackedFlask(Frame f, Mount m)
        {
            var flask = Hang(f, m, "Flask", new Vector3(0, -0.02f, 0.05f));
            var potion = Palette.Hex(0x7AD85A);
            MCan(f, flask, new Vector3(0, -0.03f, 0), new Vector3(0.04f, 0.03f, 0.04f), Wood);
            MCan(f, flask, new Vector3(0, -0.07f, 0), new Vector3(0.05f, 0.03f, 0.05f), Palette.Hex(0xBFE8F2));
            MBall(f, flask, new Vector3(0, -0.17f, 0), new Vector3(0.15f, 0.16f, 0.14f), potion, emission: 0.6f);
            for (int i = 0; i < 3; i++) MBox(f, flask, new Vector3(0.03f + i * 0.012f, -0.14f - i * 0.035f, 0.07f), new Vector3(0.008f, 0.04f, 0.008f), Ink, new Vector3(0, 0, i % 2 == 0 ? 30 : -30));
            MPill(f, flask, new Vector3(0.02f, -0.27f, 0.02f), new Vector3(0.025f, 0.04f, 0.025f), potion, emission: 0.8f);
            AddFx(f, new FxEmitter
            {
                Anchor = flask.Parent, Offset = MP(flask, new Vector3(0.02f, -0.29f, 0.02f)), Velocity = new Vector3(0, -0.6f, 0),
                Color = new Color(0.5f, 0.9f, 0.35f, 0.9f), Size = 0.04f, Life = 0.5f, Rate = 2.2f,
            });
            Sway(f, flask.Parent, 4f, 0.7f, 0.7f);
        }

        /// <summary>Mirror-Handed: a round hand mirror on the belt.</summary>
        private static void HandMirror(Frame f, Mount m)
        {
            MCan(f, m, new Vector3(0, -0.06f, 0.05f), new Vector3(0.04f, 0.07f, 0.04f), GoldDark);
            MCan(f, m, new Vector3(0, -0.21f, 0.05f), new Vector3(0.2f, 0.02f, 0.2f), Gold, new Vector3(90, 0, 0), 0.3f);
            MCan(f, m, new Vector3(0, -0.21f, 0.065f), new Vector3(0.16f, 0.01f, 0.16f), Palette.Hex(0xDDEEFF), new Vector3(90, 0, 0), 1.4f);
        }

        /// <summary>Colorblind: a rose-tinted monocle on a chain.</summary>
        private static void RoseMonocle(Frame f, Mount m)
        {
            var at = m;
            if (m.Slot == Slot.Eyes) at.Origin = MP(m, new Vector3(0.097f, -0.004f, 0.005f));
            else at.Origin = MP(m, new Vector3(0, -0.06f, 0.02f));
            MRing(f, at, Vector3.zero, new Vector3(0.17f, 0.5f, 0.17f), Gold, new Vector3(90, 0, 0), 0.4f);
            MCan(f, at, Vector3.zero, new Vector3(0.14f, 0.008f, 0.14f), Palette.Hex(0xFF7AB0), new Vector3(90, 0, 0), 1.3f);
            if (m.Slot == Slot.Eyes)
            {
                f.Kit.Arc(f.Head, new Vector3(0.18f, 0.0f, 0.1f), new Vector2(0.08f, 0.12f), 200, 330, 5, new Vector2(0.01f, 0.01f), Gold, new Vector3(0, 70, 0));
            }
        }

        /// <summary>Nearsighted: thick round glasses with a strap round the back of the head.</summary>
        private static void Glasses(Frame f, Mount m)
        {
            var frame = Palette.Hex(0x3A2A22);
            for (int s = -1; s <= 1; s += 2)
            {
                MRing(f, m, new Vector3(0.1f * s, -0.004f, 0), new Vector3(0.18f, 0.6f, 0.18f), frame, new Vector3(90, 0, 0));
                MCan(f, m, new Vector3(0.1f * s, -0.004f, 0.004f), new Vector3(0.15f, 0.01f, 0.15f), Palette.Hex(0xCFEFFF), new Vector3(90, 0, 0), 0.5f);
                MBox(f, m, new Vector3(0.12f * s, 0.04f, 0.012f), new Vector3(0.035f, 0.022f, 0.01f), Color.white, new Vector3(0, 0, 30f * s), 1.6f);
            }

            MBox(f, m, new Vector3(0, 0.005f, 0.005f), new Vector3(0.06f, 0.02f, 0.02f), frame);
            float r = f.Gear == Headgear.Helmet ? 0.64f : 0.56f;
            var strap = Palette.Hex(0xE2405A);
            f.Kit.Ring(f.Head, new Vector3(0, 0.135f, -0.02f), new Vector3(r, 0.5f, r), strap);
            f.Kit.Box(f.Head, new Vector3(0, 0.135f, -r * 0.52f), new Vector3(0.12f, 0.08f, 0.04f), Gold, emission: 0.3f);
        }

        /// <summary>Optimist: a bright balloon tied to the belt, floating up beside the head.</summary>
        private static void Balloon(Frame f, Mount m)
        {
            var yellow = Palette.Hex(0xFFC51F);
            // It floats out over the shield shoulder, wherever on the belt it is tied, so it stays clear of the enemy.
            var target = new Vector3(-0.46f, f.BeltY + 1.0f, -f.TorsoD * 0.5f - 0.1f);
            var top = Quaternion.Inverse(m.Turn) * (target - m.Origin) / Mathf.Max(0.3f, m.Scale);
            var ball = Hang(f, m, "Balloon", top + new Vector3(0, 0.25f, 0));
            MBall(f, ball, Vector3.zero, new Vector3(0.36f, 0.42f, 0.36f), yellow, emission: 0.25f);
            MBall(f, ball, new Vector3(-0.07f, 0.09f, 0.14f), new Vector3(0.07f, 0.1f, 0.04f), Color.white, emission: 1.2f);
            MCone(f, ball, new Vector3(0, -0.23f, 0), new Vector3(0.06f, 0.05f, 0.06f), yellow, new Vector3(180, 0, 0));
            MBox(f, m, top * 0.5f, new Vector3(0.008f, top.magnitude, 0.008f), Wool, Quaternion.FromToRotation(Vector3.up, top).eulerAngles);
            Float(f, ball.Parent);
        }

        /// <summary>Squeamish: a handkerchief always at hand.</summary>
        private static void Hanky(Frame f, Mount m)
        {
            var cloth = Palette.Hex(0xF4EFE0);
            var at = Hang(f, m, "Hanky", new Vector3(0, -0.05f, 0.04f));
            MBox(f, at, new Vector3(0, -0.13f, 0), new Vector3(0.2f, 0.24f, 0.012f), cloth, new Vector3(0, 0, 8));
            MBox(f, at, new Vector3(0.03f, -0.1f, 0.01f), new Vector3(0.15f, 0.18f, 0.012f), cloth, new Vector3(0, 20, -14));
            MBox(f, at, new Vector3(0, -0.25f, 0.002f), new Vector3(0.2f, 0.015f, 0.014f), Palette.Hex(0x9AB8FF), new Vector3(0, 0, 8));
            Sway(f, at.Parent, 6f, 0.8f, 0.7f);
        }

        private static void Plaster(Frame f, Mount m)
        {
            var tape = Palette.Hex(0xF2D3A8);
            if (m.Slot == Slot.Forehead)
            {
                f.Kit.Box(f.Head, new Vector3(0.07f, 0.3f, 0.21f), new Vector3(0.14f, 0.045f, 0.015f), tape, new Vector3(-20, 0, 35));
                f.Kit.Box(f.Head, new Vector3(0.07f, 0.3f, 0.212f), new Vector3(0.14f, 0.045f, 0.015f), tape, new Vector3(-20, 0, -35));
                return;
            }

            MBox(f, m, Vector3.zero, new Vector3(0.18f, 0.055f, 0.015f), tape, new Vector3(0, 0, 40));
            MBox(f, m, new Vector3(0, 0, 0.003f), new Vector3(0.18f, 0.055f, 0.015f), tape, new Vector3(0, 0, -40));
            // A second plaster on the back of the head, for the camera behind.
            f.Kit.Box(f.Head, new Vector3(0.12f, f.Gear == Headgear.Helmet ? 0.34f : 0.3f, -0.27f), new Vector3(0.16f, 0.05f, 0.015f), tape, new Vector3(30, 0, 30));
            f.Kit.Box(f.Head, new Vector3(0.12f, f.Gear == Headgear.Helmet ? 0.34f : 0.3f, -0.272f), new Vector3(0.16f, 0.05f, 0.015f), tape, new Vector3(30, 0, -30));
        }

        /// <summary>Daydreamer: a thought cloud that drifts above the head, with a trail of puffs down to it.</summary>
        private static void Cloud(Frame f, Mount m)
        {
            bool above = m.Slot == Slot.Above;
            var cloud = Hang(f, m, "Cloud", above ? Vector3.zero : new Vector3(0, 0.25f, 0));
            cloud.Scale = (above ? 1.25f : 0.85f) * m.Scale;
            MBall(f, cloud, Vector3.zero, new Vector3(0.24f, 0.19f, 0.2f), Wool, emission: 0.4f);
            MBall(f, cloud, new Vector3(-0.13f, -0.02f, 0), new Vector3(0.18f, 0.15f, 0.16f), Wool, emission: 0.4f);
            MBall(f, cloud, new Vector3(0.13f, -0.02f, 0.01f), new Vector3(0.18f, 0.15f, 0.16f), Wool, emission: 0.4f);
            MBall(f, cloud, new Vector3(0.04f, 0.09f, -0.02f), new Vector3(0.17f, 0.15f, 0.16f), Wool, emission: 0.4f);
            MBall(f, cloud, new Vector3(-0.11f, -0.16f, 0.02f), Vector3.one * 0.065f, Wool, emission: 0.4f);
            MBall(f, cloud, new Vector3(-0.16f, -0.24f, 0.03f), Vector3.one * 0.045f, Wool, emission: 0.4f);
            Float(f, cloud.Parent);
        }

        /// <summary>Seasick: a wooden pail, just in case.</summary>
        private static void Pail(Frame f, Mount m)
        {
            var pail = Hang(f, m, "Pail", new Vector3(0, -0.02f, 0.08f));
            MArc(f, pail, new Vector3(0, -0.1f, 0), new Vector2(0.11f, 0.1f), 0, 180, 6, new Vector2(0.015f, 0.015f), Iron);
            MCone(f, pail, new Vector3(0, -0.22f, 0), new Vector3(0.24f, 0.22f, 0.24f), Wood, new Vector3(180, 0, 0));
            MRing(f, pail, new Vector3(0, -0.16f, 0), new Vector3(0.24f, 0.3f, 0.24f), Iron);
            MRing(f, pail, new Vector3(0, -0.28f, 0), new Vector3(0.18f, 0.3f, 0.18f), Iron);
            Sway(f, pail.Parent, 5f, 0.5f, 0.8f);
        }

        /// <summary>Cursed Blood: a broken manacle on the off wrist, its chain dangling.</summary>
        private static void Manacle(Frame f, Mount m)
        {
            bool wrist = m.Slot == Slot.Wrist;
            float r = wrist ? f.ArmT * 1.5f : 0.14f;
            MCan(f, m, wrist ? Vector3.zero : new Vector3(0, -0.06f, 0.06f), new Vector3(r, 0.06f, r), Iron);
            MRing(f, m, wrist ? Vector3.zero : new Vector3(0, -0.06f, 0.06f), new Vector3(r * 1.05f, 0.5f, r * 1.05f), IronLight);
            var chain = Hang(f, m, "Chain", wrist ? new Vector3(r * 0.5f, -0.02f, 0) : new Vector3(0, -0.1f, 0.06f));
            for (int i = 0; i < 5; i++)
            {
                MRing(f, chain, new Vector3(0, -0.04f - i * 0.065f, 0), new Vector3(0.06f, 0.4f, 0.09f), i == 4 ? Curse : Iron, new Vector3(0, i % 2 == 0 ? 0 : 90, 90), i == 4 ? 0.8f : 0f);
            }

            Sway(f, chain.Parent, 8f, 0.6f, 0.9f);
        }

        /// <summary>Thin-Skinned: a wide straw sun hat; under a helmet, a cloth flap hanging down the neck instead.</summary>
        private static void SunHat(Frame f, Mount m)
        {
            var cloth = Palette.Hex(0xF4EFE0);
            if (m.Slot != Slot.Crown || f.Gear == Headgear.Helmet)
            {
                // Havelock: a white flap from the back of the head down over the neck.
                var h = f.Head;
                float r = f.Gear == Headgear.Helmet ? 0.31f : 0.27f;
                f.Kit.Box(h, new Vector3(0, 0.04f, -r - 0.02f), new Vector3(0.5f, 0.34f, 0.02f), cloth, new Vector3(12, 0, 0));
                for (int s = -1; s <= 1; s += 2) f.Kit.Box(h, new Vector3(0.25f * s, 0.06f, -r * 0.6f), new Vector3(0.02f, 0.28f, 0.26f), cloth, new Vector3(8, 0, -8f * s));
                f.Kit.Box(h, new Vector3(0, -0.13f, -r - 0.05f), new Vector3(0.5f, 0.02f, 0.03f), Palette.Hex(0xE2405A), new Vector3(12, 0, 0));
                return;
            }

            var hat = Hang(f, m, "SunHat", new Vector3(0, -0.06f, 0), new Vector3(-8, 0, 0));
            MCan(f, hat, Vector3.zero, new Vector3(1.0f, 0.02f, 0.96f), Straw);
            MRing(f, hat, new Vector3(0, 0.004f, 0), new Vector3(0.99f, 0.15f, 0.95f), Palette.Hex(0xC9A050));
            MBall(f, hat, new Vector3(0, 0.08f, 0), new Vector3(0.44f, 0.26f, 0.44f), Straw);
            MCan(f, hat, new Vector3(0, 0.05f, 0), new Vector3(0.45f, 0.04f, 0.45f), Palette.Hex(0xE2405A));
            MBox(f, hat, new Vector3(0.05f, 0.0f, -0.25f), new Vector3(0.06f, 0.18f, 0.015f), Palette.Hex(0xE2405A), new Vector3(20, 0, 8));
        }

        /// <summary>Shaky Hands: rope wound round the weapon arm and tied to the hand, so it cannot be dropped.</summary>
        private static void Lanyard(Frame f, Mount m)
        {
            var rope = Palette.Hex(0xC9A66B);
            for (int i = 0; i < 4; i++)
            {
                MRing(f, m, new Vector3(0, -i * 0.06f, 0), new Vector3(f.ArmT * 1.3f, 0.45f, f.ArmT * 1.3f), rope, new Vector3(0, 0, i % 2 == 0 ? 10 : -10));
            }

            MArc(f, m, new Vector3(f.ArmT * 0.6f, -f.ArmLen * 0.9f, 0.02f), new Vector2(0.08f, f.ArmLen * 0.75f), 90, 270, 6, new Vector2(0.02f, 0.02f), rope, new Vector3(0, 90, 0));
            Splint(f, f.WeaponArm);
        }

        /// <summary>Glass Cannon: crystal clusters growing where the pauldrons were; a single cluster on the back when the shoulders are taken.</summary>
        private static void Crystals(Frame f, Mount m)
        {
            if (m.Slot == Slot.ShoulderPads)
            {
                for (int s = -1; s <= 1; s += 2) CrystalCluster(f, ShoulderTop(f, s, -0.02f), s, Crystal, 1.3f);
                return;
            }

            var back = m;
            back.Origin = MP(m, new Vector3(0, 0.12f, 0.04f));
            CrystalCluster(f, back, 1, Crystal, 1.1f);
        }

        private static void CrystalCluster(Frame f, Mount m, int side, Color color, float size)
        {
            var light = Color.Lerp(color, Color.white, 0.4f);
            MCone(f, m, new Vector3(0, 0.12f, 0) * size, new Vector3(0.12f, 0.32f, 0.12f) * size, color, new Vector3(0, 0, -12f * side), 1.2f);
            MCone(f, m, new Vector3(0.08f * side, 0.07f, -0.04f) * size, new Vector3(0.09f, 0.22f, 0.09f) * size, light, new Vector3(-14, 0, -44f * side), 1.2f);
            MCone(f, m, new Vector3(-0.05f * side, 0.06f, 0.05f) * size, new Vector3(0.08f, 0.18f, 0.08f) * size, color, new Vector3(24, 0, 28f * side), 1.2f);
            MCone(f, m, new Vector3(0.02f * side, 0.05f, -0.09f) * size, new Vector3(0.07f, 0.16f, 0.07f) * size, light, new Vector3(-40, 0, 8f * side), 1.2f);
        }

        /// <summary>Old Soul: a long pipe, smoking.</summary>
        private static void Pipe(Frame f, Mount m)
        {
            if (m.Slot == Slot.Face)
            {
                var h = f.Head;
                float z = f.BeardStyle >= BeardStyle.Full ? 0.27f : 0.23f;
                f.Kit.Box(h, new Vector3(-0.08f, -0.04f, z + 0.03f), new Vector3(0.025f, 0.025f, 0.16f), WoodDark, new Vector3(10, -40, 0));
                f.Kit.Can(h, new Vector3(-0.16f, -0.02f, z + 0.1f), new Vector3(0.07f, 0.06f, 0.07f), Wood);
                f.Kit.Can(h, new Vector3(-0.16f, 0.015f, z + 0.1f), new Vector3(0.05f, 0.005f, 0.05f), Ember, emission: 2f);
                AddFx(f, new FxEmitter
                {
                    Anchor = h, Offset = new Vector3(-0.16f, 0.05f, z + 0.1f), Spread = new Vector3(0.01f, 0.01f, 0.01f),
                    Velocity = new Vector3(0, 0.3f, 0), Jitter = new Vector3(0.08f, 0.05f, 0.08f), Color = new Color(0.85f, 0.85f, 0.88f, 0.55f),
                    Size = 0.12f, Life = 1.6f, Rate = 2.5f,
                });
                return;
            }

            MBox(f, m, new Vector3(0, -0.1f, 0.05f), new Vector3(0.025f, 0.2f, 0.025f), WoodDark, new Vector3(0, 0, 20));
            MCan(f, m, new Vector3(0.04f, -0.2f, 0.05f), new Vector3(0.07f, 0.06f, 0.07f), Wood);
        }

        /// <summary>Old Soul: a string of worry beads with a tassel.</summary>
        private static void CharmBeads(Frame f, Mount m)
        {
            var beads = Hang(f, m, "Beads", new Vector3(0, -0.02f, 0.05f));
            var bead = Palette.Hex(0x8A3A2A);
            for (int i = 0; i < 9; i++)
            {
                float a = (i / 9f) * Mathf.PI;
                MBall(f, beads, new Vector3(Mathf.Cos(a) * 0.07f, -0.06f - Mathf.Sin(a) * 0.14f, 0), Vector3.one * 0.04f, i == 4 ? Gold : bead, emission: i == 4 ? 0.5f : 0f);
            }

            MCone(f, beads, new Vector3(0, -0.26f, 0), new Vector3(0.06f, 0.1f, 0.06f), f.Crest, new Vector3(180, 0, 0));
            Sway(f, beads.Parent, 5f, 0.6f, 0.8f);
        }

        /// <summary>Sleepy: a long striped nightcap with a pompom that flops; a pillow strapped at the back when the head is taken.</summary>
        private static void Nightcap(Frame f, Mount m)
        {
            var stripe = Palette.Hex(0x9AB8FF);
            if (m.Slot == Slot.Crown)
            {
                float r = f.Gear == Headgear.Helmet ? 0.64f : f.Gear == Headgear.Topknot ? 0.56f : 0.54f;
                var cap = m;
                cap.Origin = MP(m, new Vector3(0, -0.1f, 0));
                MRing(f, cap, new Vector3(0, -0.02f, 0), new Vector3(r, 0.7f, r), Wool);
                MCone(f, cap, new Vector3(0, 0.13f, -0.03f), new Vector3(r * 0.86f, 0.36f, r * 0.86f), stripe, new Vector3(-14, 0, 0));
                MRing(f, cap, new Vector3(0, 0.1f, -0.02f), new Vector3(r * 0.72f, 0.4f, r * 0.72f), Wool, new Vector3(-14, 0, 0));
                var tip = Hang(f, cap, "CapTip", new Vector3(0, 0.28f, -0.08f), new Vector3(-75, 0, 0));
                MCone(f, tip, new Vector3(0, 0.12f, 0), new Vector3(0.22f, 0.28f, 0.22f), stripe);
                MRing(f, tip, new Vector3(0, 0.08f, 0), new Vector3(0.19f, 0.4f, 0.19f), Wool);
                MBall(f, tip, new Vector3(0, 0.28f, 0), Vector3.one * 0.14f, Wool, emission: 0.2f);
                Sway(f, tip.Parent, 6f, 0.5f, 0.6f);
                return;
            }

            MBall(f, m, new Vector3(0, 0.02f, 0.08f), new Vector3(0.42f, 0.24f, 0.16f), Wool);
            MBox(f, m, new Vector3(0, 0.02f, 0.08f), new Vector3(0.42f, 0.04f, 0.17f), stripe);
            MBox(f, m, new Vector3(0, 0.02f, 0.08f), new Vector3(0.04f, 0.26f, 0.18f), LeatherDark);
        }

        /// <summary>Sleepy: three Zs drifting up from the head.</summary>
        private static void Zzz(Frame f, Mount m)
        {
            var z = Hang(f, m, "Zzz", new Vector3(0.22f, -0.12f, 0.0f), new Vector3(0, 180, 0));
            var c = Palette.Hex(0xCFE0FF);
            for (int i = 0; i < 3; i++)
            {
                float s = 0.06f + i * 0.025f;
                var at = new Vector3(i * 0.09f, i * 0.13f, 0);
                MBox(f, z, at + new Vector3(0, s, 0), new Vector3(s * 1.6f, s * 0.35f, 0.03f), c, emission: 0.8f);
                MBox(f, z, at - new Vector3(0, s, 0), new Vector3(s * 1.6f, s * 0.35f, 0.03f), c, emission: 0.8f);
                MBox(f, z, at, new Vector3(s * 2.3f, s * 0.32f, 0.03f), c, new Vector3(0, 0, 52), 0.8f);
            }

            Float(f, z.Parent);
        }

        private static void IronBoots(Frame f, Mount m)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                var leg = s > 0 ? f.Rig.rightLeg : f.Rig.leftLeg;
                float floor = -f.Hip;
                float w = f.LegT;
                f.Kit.Ball(leg, new Vector3(0, floor + 0.11f, 0.06f), new Vector3(w * 2.1f, 0.27f, w * 2.6f), Iron);
                f.Kit.Box(leg, new Vector3(0, floor + 0.035f, 0.06f), new Vector3(w * 2.1f, 0.07f, w * 2.6f), Palette.Hex(0x3A3F48));
                f.Kit.Can(leg, new Vector3(0, floor + 0.27f, 0), new Vector3(w * 1.8f, 0.1f, w * 1.8f), IronLight);
                f.Kit.Ring(leg, new Vector3(0, floor + 0.27f, 0), new Vector3(w * 1.95f, 0.6f, w * 1.95f), Iron);
                for (int i = -1; i <= 1; i += 2) f.Kit.Ball(leg, new Vector3(w * 0.9f * i, floor + 0.27f, 0), Vector3.one * 0.06f, Gold, emission: 0.25f);
                f.Kit.Box(leg, new Vector3(0, floor + 0.12f, -w * 1.1f), new Vector3(w * 1.2f, 0.12f, 0.06f), IronLight);
            }
        }

        private static void Drumstick(Frame f, Mount m)
        {
            var meat = Hang(f, m, "Drumstick", new Vector3(0, -0.02f, 0.06f), new Vector3(0, 0, 30));
            MCan(f, meat, new Vector3(0, -0.04f, 0), new Vector3(0.012f, 0.04f, 0.012f), Leather);
            MBall(f, meat, new Vector3(0, -0.24f, 0), new Vector3(0.2f, 0.24f, 0.18f), Palette.Hex(0xA0522D));
            MBall(f, meat, new Vector3(-0.03f, -0.2f, 0.06f), new Vector3(0.08f, 0.08f, 0.05f), Palette.Hex(0xC9783F));
            MPill(f, meat, new Vector3(0, -0.07f, 0), new Vector3(0.05f, 0.08f, 0.05f), Ivory);
            for (int s = -1; s <= 1; s += 2) MBall(f, meat, new Vector3(0.03f * s, -0.0f, 0), Vector3.one * 0.055f, Ivory);
            Sway(f, meat.Parent, 4f, 0.7f, 0.7f);
        }

        private static void Canteen(Frame f, Mount m)
        {
            var blue = Palette.Hex(0x3D7BF2);
            MBall(f, m, new Vector3(0, -0.16f, 0.05f), new Vector3(0.26f, 0.28f, 0.1f), blue);
            MRing(f, m, new Vector3(0, -0.16f, 0.05f), new Vector3(0.28f, 0.4f, 0.28f), Leather, new Vector3(90, 0, 0));
            MCan(f, m, new Vector3(0, -0.01f, 0.05f), new Vector3(0.06f, 0.04f, 0.06f), Wood);
            MBox(f, m, new Vector3(0, -0.16f, 0.105f), new Vector3(0.1f, 0.03f, 0.01f), Wool, emission: 0.4f);
            MBox(f, m, new Vector3(0, -0.16f, 0.105f), new Vector3(0.03f, 0.1f, 0.01f), Wool, emission: 0.4f);
            // Its strap runs over the shoulder and across the cape.
            float tilt = 32f * m.Side;
            f.Kit.Box(f.Body, new Vector3(0, f.ShoulderY * 0.62f, -BackZ(f) - 0.01f), new Vector3(0.07f, f.ShoulderY * 1.5f, 0.025f), blue, new Vector3(0, 0, tilt));
            f.Kit.Box(f.Body, new Vector3(0, f.ShoulderY * 0.62f, -BackZ(f) - 0.02f), new Vector3(0.025f, f.ShoulderY * 1.5f, 0.025f), Wool, new Vector3(0, 0, tilt), 0.3f);
        }

        /// <summary>Hypochondriac: a thick striped scarf wound round the neck; its tails hang down the back.</summary>
        private static void Scarf(Frame f, Mount m)
        {
            var wool = Palette.Hex(0xE8B04A);
            var band = Palette.Hex(0xC8303A);
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                MBall(f, m, dir * 0.15f + new Vector3(0, 0.03f + (i % 2) * 0.015f, 0), new Vector3(0.19f, 0.17f, 0.19f), i % 3 == 0 ? band : wool, new Vector3(0, a * Mathf.Rad2Deg, 0));
            }

            // The tails hang over the cape, so the scarf reads from behind.
            float back = (BackZ(f) + 0.02f) / Mathf.Max(0.5f, m.Scale);
            var tails = Hang(f, m, "ScarfTails", new Vector3(0.07f, 0.0f, -back), new Vector3(-8, 0, 0));
            MBox(f, tails, new Vector3(0, -0.3f, -0.02f), new Vector3(0.17f, 0.6f, 0.05f), wool, new Vector3(0, 0, -6));
            MBox(f, tails, new Vector3(0.13f, -0.24f, -0.03f), new Vector3(0.16f, 0.48f, 0.05f), wool, new Vector3(0, 0, 12));
            for (int i = 0; i < 3; i++)
            {
                MBox(f, tails, new Vector3(-0.005f * i, -0.12f - i * 0.18f, -0.025f), new Vector3(0.175f, 0.06f, 0.055f), band, new Vector3(0, 0, -6));
                MBox(f, tails, new Vector3(0.13f + 0.03f * i, -0.1f - i * 0.15f, -0.035f), new Vector3(0.165f, 0.06f, 0.055f), band, new Vector3(0, 0, 12));
            }

            Sway(f, tails.Parent, 4f, 0.5f, 0.6f);
        }

        private static void PillPouch(Frame f, Mount m)
        {
            MBox(f, m, new Vector3(0, -0.12f, 0.05f), new Vector3(0.18f, 0.16f, 0.08f), Wool);
            MBox(f, m, new Vector3(0, -0.12f, 0.095f), new Vector3(0.1f, 0.03f, 0.01f), Palette.Hex(0xE2405A), emission: 0.3f);
            MBox(f, m, new Vector3(0, -0.12f, 0.095f), new Vector3(0.03f, 0.1f, 0.01f), Palette.Hex(0xE2405A), emission: 0.3f);
            for (int i = 0; i < 3; i++) MPill(f, m, new Vector3(-0.05f + i * 0.05f, -0.02f, 0.05f), new Vector3(0.03f, 0.04f, 0.03f), i == 1 ? Palette.Hex(0x5CC8FF) : Palette.Hex(0xF2B632), new Vector3(0, 0, 70));
        }

        /// <summary>Magpie: a necklace heavy with gold and stolen gems, or a pouch of them on the belt.</summary>
        private static void Trinkets(Frame f, Mount m)
        {
            Color[] gem = { Palette.Hex(0xE2405A), Palette.Hex(0x3D7BF2), Palette.Hex(0x2FBF71) };
            if (m.Slot == Slot.Neck)
            {
                MRing(f, m, new Vector3(0, 0.01f, 0.02f), new Vector3(0.42f, 0.18f, 0.46f), Gold, new Vector3(-24, 0, 0), 0.4f);
                for (int i = 0; i < 7; i++)
                {
                    float a = (-75f + i * 25f) * Mathf.Deg2Rad;
                    var at = new Vector3(Mathf.Sin(a) * 0.19f, -0.08f - 0.025f * (3 - Mathf.Abs(i - 3)), Mathf.Cos(a) * 0.22f + 0.02f);
                    if (i % 2 == 0) MCan(f, m, at, new Vector3(0.08f, 0.014f, 0.08f), Gold, new Vector3(70, 0, 0), 0.7f);
                    else MBall(f, m, at, Vector3.one * 0.07f, gem[i % 3], emission: 1f);
                }

                // The clasp at the back, where the camera sees it.
                MBall(f, m, new Vector3(0, 0.02f, -0.2f), new Vector3(0.08f, 0.08f, 0.05f), Gold, emission: 0.6f);
                return;
            }

            var pouch = Hang(f, m, "Trinkets", new Vector3(0, -0.02f, 0.05f));
            MBall(f, pouch, new Vector3(0, -0.14f, 0), new Vector3(0.2f, 0.21f, 0.15f), Palette.Hex(0x6E2B3A));
            for (int i = 0; i < 3; i++) MBall(f, pouch, new Vector3(-0.05f + i * 0.05f, -0.04f, 0.0f), Vector3.one * 0.055f, gem[i], emission: 1f);
            MCan(f, pouch, new Vector3(0.02f, -0.17f, 0.08f), new Vector3(0.07f, 0.012f, 0.07f), Gold, new Vector3(90, 0, 0), 0.7f);
            Sway(f, pouch.Parent, 4f, 0.7f, 0.7f);
        }

        /// <summary>Magpie: a big ring of keys that fit nothing the heir owns.</summary>
        private static void KeyRing(Frame f, Mount m)
        {
            var ring = Hang(f, m, "Keys", new Vector3(0, -0.03f, 0.05f));
            MRing(f, ring, new Vector3(0, -0.06f, 0), new Vector3(0.12f, 0.3f, 0.12f), IronLight, new Vector3(90, 0, 0));
            Color[] metal = { Gold, IronLight, Palette.Hex(0xC8743A), Gold };
            for (int i = 0; i < 4; i++)
            {
                float tilt = -36f + i * 24f;
                var turn = Quaternion.Euler(0, 0, tilt);
                MBox(f, ring, new Vector3(0, -0.12f, 0) + turn * new Vector3(0, -0.06f, 0), new Vector3(0.018f, 0.12f, 0.012f), metal[i], new Vector3(0, 0, tilt), 0.3f);
                MRing(f, ring, new Vector3(0, -0.12f, 0) + turn * new Vector3(0, 0.0f, 0), new Vector3(0.045f, 0.4f, 0.045f), metal[i], new Vector3(90, 0, tilt), 0.3f);
                MBox(f, ring, new Vector3(0, -0.12f, 0) + turn * new Vector3(0.015f, -0.11f, 0), new Vector3(0.025f, 0.02f, 0.012f), metal[i], new Vector3(0, 0, tilt));
            }

            Sway(f, ring.Parent, 6f, 0.8f, 0.8f);
        }

        /// <summary>Paranoid: a strap of daggers round the thigh, hilts up and ready.</summary>
        private static void ThighDaggers(Frame f, Mount m)
        {
            float r = f.LegT * 1.25f;
            var thigh = m;
            if (m.Slot == Slot.Thigh)
            {
                thigh.Origin = new Vector3(0, -f.Hip * 0.3f, 0);
                thigh.Turn = Quaternion.identity;
                MRing(f, thigh, Vector3.zero, new Vector3(r, 0.5f, r), LeatherDark);
                MRing(f, thigh, new Vector3(0, -0.1f, 0), new Vector3(r, 0.5f, r), LeatherDark);
            }

            for (int i = -1; i <= 1; i++)
            {
                float a = (90f + i * 40f) * Mathf.Deg2Rad;
                var at = m.Slot == Slot.Thigh ? new Vector3(Mathf.Sin(a) * r * 0.52f, -0.05f, Mathf.Cos(a) * r * 0.52f) : new Vector3(i * 0.06f, -0.12f, 0.05f);
                MBox(f, thigh, at + new Vector3(0, -0.04f, 0), new Vector3(0.04f, 0.16f, 0.03f), Leather);
                MBox(f, thigh, at + new Vector3(0, 0.07f, 0), new Vector3(0.09f, 0.02f, 0.03f), SteelDark);
                MCan(f, thigh, at + new Vector3(0, 0.12f, 0), new Vector3(0.025f, 0.05f, 0.025f), LeatherDark);
                MBall(f, thigh, at + new Vector3(0, 0.17f, 0), Vector3.one * 0.03f, Steel, emission: 0.3f);
            }
        }

        /// <summary>Collector: a satchel bulging with finds, things poking out of the flap.</summary>
        private static void Satchel(Frame f, Mount m)
        {
            var bag = Palette.Hex(0x7A5232);
            MBall(f, m, new Vector3(0, -0.12f, 0.08f), new Vector3(0.4f, 0.28f, 0.2f), bag);
            MBox(f, m, new Vector3(0, -0.04f, 0.17f), new Vector3(0.38f, 0.12f, 0.03f), Palette.Hex(0x5E3E25), new Vector3(14, 0, 0));
            MBox(f, m, new Vector3(0, -0.08f, 0.19f), new Vector3(0.06f, 0.06f, 0.012f), Gold, emission: 0.3f);
            MCan(f, m, new Vector3(-0.12f, 0.06f, 0.08f), new Vector3(0.06f, 0.12f, 0.06f), Ivory, new Vector3(0, 0, 14));
            MCan(f, m, new Vector3(0.1f, 0.06f, 0.07f), new Vector3(0.07f, 0.08f, 0.07f), Palette.Hex(0x9FF0FF), emission: 0.6f);
            MBall(f, m, new Vector3(0.1f, 0.12f, 0.07f), Vector3.one * 0.04f, Wood);
            MBox(f, m, new Vector3(0, 0.07f, 0.1f), new Vector3(0.05f, 0.16f, 0.02f), Palette.Hex(0xE2405A), new Vector3(0, 0, -10));
        }

        /// <summary>Collector: a big magnifying glass on the belt.</summary>
        private static void Magnifier(Frame f, Mount m)
        {
            var lens = Hang(f, m, "Magnifier", new Vector3(0, -0.02f, 0.05f), new Vector3(0, 0, 15));
            MCan(f, lens, new Vector3(0, -0.07f, 0), new Vector3(0.035f, 0.08f, 0.035f), WoodDark);
            MRing(f, lens, new Vector3(0, -0.24f, 0), new Vector3(0.2f, 0.35f, 0.2f), Gold, new Vector3(90, 0, 0), 0.3f);
            MCan(f, lens, new Vector3(0, -0.24f, 0), new Vector3(0.17f, 0.008f, 0.17f), Palette.Hex(0xCFEFFF), new Vector3(90, 0, 0), 1f);
            Sway(f, lens.Parent, 5f, 0.7f, 0.7f);
        }

        /// <summary>Late Bloomer: a sapling growing out of the head, leaves and a first bud.</summary>
        private static void Sapling(Frame f, Mount m)
        {
            var tree = Hang(f, m, "Sapling", Vector3.zero, m.Slot == Slot.HeadSide ? new Vector3(0, 0, 10f * m.Side) : Vector3.zero);
            MCan(f, tree, new Vector3(0, 0.12f, 0), new Vector3(0.035f, 0.13f, 0.035f), Palette.Hex(0x7A5A36));
            MBox(f, tree, new Vector3(0.05f, 0.2f, 0), new Vector3(0.02f, 0.12f, 0.02f), Palette.Hex(0x7A5A36), new Vector3(0, 0, -40));
            MBall(f, tree, new Vector3(0, 0.32f, 0), new Vector3(0.2f, 0.16f, 0.2f), Leaf, emission: 0.2f);
            MBall(f, tree, new Vector3(-0.09f, 0.25f, 0.02f), new Vector3(0.14f, 0.11f, 0.14f), LeafDark);
            MBall(f, tree, new Vector3(0.11f, 0.27f, -0.02f), new Vector3(0.14f, 0.11f, 0.14f), Leaf, emission: 0.2f);
            MBall(f, tree, new Vector3(0.03f, 0.41f, 0.04f), Vector3.one * 0.06f, Palette.Hex(0xF06BA8), emission: 0.4f);
            Sway(f, tree.Parent, 7f, 0.6f, 0.5f);
        }

        /// <summary>Early Riser: a red rooster's comb on top of the head; rooster feathers at the side when the crown is taken.</summary>
        private static void RoosterComb(Frame f, Mount m)
        {
            var red = Palette.Hex(0xE2304A);
            if (m.Slot == Slot.Crown)
            {
                for (int i = 0; i < 5; i++)
                {
                    float z = 0.16f - i * 0.08f;
                    float tall = 0.12f + 0.05f * (2 - Mathf.Abs(i - 2) * 0.8f);
                    MBall(f, m, new Vector3(0, tall * 0.5f, z), new Vector3(0.05f, tall, 0.09f), red, new Vector3(-(i - 2) * 14f, 0, 0), 0.2f);
                }

                MBox(f, m, new Vector3(0, -0.01f, 0), new Vector3(0.05f, 0.04f, 0.4f), red);
                return;
            }

            var plume = Hang(f, m, "Rooster", Vector3.zero, new Vector3(-15, 0, 10f * m.Side));
            Color[] colors = { red, Palette.Hex(0xF2762E), Palette.Hex(0xF2B632) };
            for (int i = 0; i < 3; i++)
            {
                float tilt = (i - 1) * 16f;
                MPill(f, plume, new Vector3((i - 1) * 0.03f, 0.18f, -0.02f * i), new Vector3(0.07f, 0.19f, 0.025f), colors[i], new Vector3(-10 - i * 8, 0, tilt));
            }

            Sway(f, plume.Parent, 6f, 0.7f, 0.4f);
        }

        /// <summary>Hoarder: an overloaded pack piled higher than the head; a big sack at the hip when the back is taken.</summary>
        private static void Pack(Frame f, Mount m)
        {
            var canvas = Palette.Hex(0x8A5A36);
            var canvasDark = Palette.Hex(0x6B4426);
            if (m.Slot == Slot.Back)
            {
                MBox(f, m, new Vector3(0, 0.04f, 0.2f), new Vector3(0.58f, 0.64f, 0.34f), canvas);
                MBox(f, m, new Vector3(0, 0.32f, 0.21f), new Vector3(0.6f, 0.12f, 0.36f), canvasDark);
                MBox(f, m, new Vector3(0, -0.02f, 0.38f), new Vector3(0.34f, 0.24f, 0.06f), canvasDark);
                MBall(f, m, new Vector3(0, -0.02f, 0.42f), Vector3.one * 0.06f, Gold, emission: 0.3f);
                // Bedroll, then a crate and a pot stacked on top, higher than the head.
                MCan(f, m, new Vector3(0, 0.48f, 0.2f), new Vector3(0.24f, 0.36f, 0.24f), Palette.Hex(0x3D7BF2), new Vector3(0, 0, 90));
                for (int s = -1; s <= 1; s += 2) MCan(f, m, new Vector3(0.16f * s, 0.48f, 0.2f), new Vector3(0.25f, 0.02f, 0.25f), Leather, new Vector3(0, 0, 90));
                MBox(f, m, new Vector3(0.05f, 0.74f, 0.2f), new Vector3(0.3f, 0.24f, 0.26f), Wood, new Vector3(0, 0, 6));
                MBall(f, m, new Vector3(-0.08f, 0.94f, 0.2f), new Vector3(0.2f, 0.18f, 0.2f), Iron);
                MCan(f, m, new Vector3(-0.08f, 1.02f, 0.2f), new Vector3(0.21f, 0.02f, 0.21f), IronLight);
                // A frying pan and a lamp hanging off the sides.
                MCan(f, m, new Vector3(-0.36f, 0.0f, 0.22f), new Vector3(0.26f, 0.02f, 0.26f), Palette.Hex(0x3A3F48), new Vector3(0, 0, 90));
                MBox(f, m, new Vector3(-0.37f, 0.2f, 0.22f), new Vector3(0.03f, 0.18f, 0.035f), Wood);
                MBall(f, m, new Vector3(0.36f, 0.1f, 0.2f), new Vector3(0.2f, 0.2f, 0.2f), Iron);
                MCan(f, m, new Vector3(0.36f, 0.19f, 0.2f), new Vector3(0.21f, 0.02f, 0.21f), IronLight);
                return;
            }

            MBall(f, m, new Vector3(0, -0.12f, 0.2f), new Vector3(0.5f, 0.46f, 0.36f), Burlap);
            MCan(f, m, new Vector3(0, 0.1f, 0.2f), new Vector3(0.15f, 0.07f, 0.15f), Palette.Hex(0xA8864F));
            MBox(f, m, new Vector3(0.05f, 0.2f, 0.2f), new Vector3(0.03f, 0.22f, 0.03f), Wood, new Vector3(0, 0, -16));
            MBall(f, m, new Vector3(0.09f, 0.31f, 0.2f), new Vector3(0.08f, 0.05f, 0.08f), IronLight);
        }

        /// <summary>Hoarder: three pouches stuffed shut on the belt.</summary>
        private static void Pouches(Frame f, Mount m)
        {
            Color[] bags = { Palette.Hex(0x7A5232), Palette.Hex(0x5E3E25), Burlap };
            for (int i = 0; i < 3; i++)
            {
                var at = new Vector3((i - 1) * 0.1f, -0.1f - (i % 2) * 0.03f, 0.06f);
                MBall(f, m, at, new Vector3(0.12f, 0.15f, 0.11f), bags[i]);
                MCan(f, m, at + new Vector3(0, 0.08f, 0), new Vector3(0.05f, 0.03f, 0.05f), LeatherDark);
            }
        }

        /// <summary>Showboat: gold epaulettes with fringes on both shoulders; a huge rosette on the chest when the shoulders are taken.</summary>
        private static void Epaulettes(Frame f, Mount m)
        {
            if (m.Slot == Slot.ShoulderPads)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    var at = ShoulderTop(f, s, 0.02f);
                    at.Scale *= 1.35f;
                    MCan(f, at, Vector3.zero, new Vector3(0.26f, 0.035f, 0.28f), Gold, new Vector3(0, 0, -14f * s), 0.4f);
                    MBall(f, at, new Vector3(0, 0.025f, 0), new Vector3(0.11f, 0.06f, 0.11f), f.Crest, emission: 0.2f);
                    for (int i = 0; i < 9; i++)
                    {
                        float a = (-110f + i * 27.5f) * Mathf.Deg2Rad;
                        MPill(f, at, new Vector3(Mathf.Cos(a) * 0.12f * s + 0.03f * s, -0.07f, Mathf.Sin(a) * 0.13f), new Vector3(0.026f, 0.07f, 0.026f), Gold, default, 0.35f);
                    }
                }

                return;
            }

            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f;
                MBall(f, m, new Vector3(Mathf.Cos(a * Mathf.Deg2Rad) * 0.06f, Mathf.Sin(a * Mathf.Deg2Rad) * 0.06f, 0), new Vector3(0.075f, 0.075f, 0.025f), f.Crest);
            }

            MBall(f, m, new Vector3(0, 0, 0.01f), new Vector3(0.08f, 0.08f, 0.035f), Gold, emission: 0.6f);
            for (int s = -1; s <= 1; s += 2) MBox(f, m, new Vector3(0.03f * s, -0.13f, 0), new Vector3(0.05f, 0.15f, 0.012f), f.Crest, new Vector3(0, 0, 10f * s));
        }

        private static void Flower(Frame f, Mount m)
        {
            var petal = Palette.Hex(0xF06BA8);
            var at = m;
            if (m.Slot == Slot.HeadSide)
            {
                at.Origin = f.Gear == Headgear.Helmet ? new Vector3(m.Side * 0.33f, 0.1f, -0.02f) : new Vector3(m.Side * 0.25f, 0.19f, -0.06f);
                at.Turn = Quaternion.Euler(0, 90f * m.Side, 0);
                at.Scale = AccessoryScale * 1.3f;
            }
            else
            {
                at.Scale = AccessoryScale * 1.2f;
            }

            for (int i = 0; i < 5; i++)
            {
                float a = i * 72f * Mathf.Deg2Rad;
                MBall(f, at, new Vector3(Mathf.Cos(a) * 0.05f, Mathf.Sin(a) * 0.05f, 0), new Vector3(0.07f, 0.07f, 0.03f), petal, emission: 0.25f);
            }

            MBall(f, at, Vector3.zero, Vector3.one * 0.045f, Palette.Hex(0xFFD23F), emission: 0.5f);
            MBall(f, at, new Vector3(0, -0.06f, -0.02f), new Vector3(0.05f, 0.025f, 0.08f), Leaf, new Vector3(30, 0, 0));
        }

        /// <summary>Gentle: a butterfly that flutters about the head.</summary>
        private static void Butterfly(Frame f, Mount m)
        {
            var fly = Hang(f, m, "Flutter", m.Slot == Slot.Above ? new Vector3(0.38f, -0.18f, 0.05f) : new Vector3(0, 0.25f, 0));
            Color[] wing = { Palette.Hex(0x7FB8FF), Palette.Hex(0xF06BA8) };
            for (int s = -1; s <= 1; s += 2)
            {
                MBall(f, fly, new Vector3(0.07f * s, 0.03f, 0), new Vector3(0.12f, 0.13f, 0.015f), wing[0], new Vector3(0, 30f * s, 20f * s), 0.5f);
                MBall(f, fly, new Vector3(0.055f * s, -0.05f, 0), new Vector3(0.08f, 0.09f, 0.015f), wing[1], new Vector3(0, 30f * s, -20f * s), 0.5f);
            }

            MPill(f, fly, Vector3.zero, new Vector3(0.025f, 0.07f, 0.025f), Ink);
            Float(f, fly.Parent);
        }

        // ---------- Combos ----------

        /// <summary>Mountain: snow-capped peaks rising off the shoulders.</summary>
        private static void SnowPeaks(Frame f, Mount m)
        {
            if (m.Slot != Slot.ShoulderPads)
            {
                MCone(f, m, new Vector3(0, 0.3f, 0.06f), new Vector3(0.36f, 0.5f, 0.24f), Stone);
                MCone(f, m, new Vector3(0, 0.47f, 0.06f), new Vector3(0.17f, 0.17f, 0.12f), Wool, emission: 0.3f);
                return;
            }

            for (int s = -1; s <= 1; s += 2)
            {
                var at = ShoulderTop(f, s, 0f);
                MCone(f, at, new Vector3(0, 0.16f, -0.02f), new Vector3(0.32f, 0.4f, 0.3f), Stone);
                MCone(f, at, new Vector3(0, 0.3f, -0.02f), new Vector3(0.15f, 0.13f, 0.14f), Wool, emission: 0.35f);
                MCone(f, at, new Vector3(0.12f * s, 0.1f, -0.08f), new Vector3(0.2f, 0.26f, 0.18f), StoneLight);
                MCone(f, at, new Vector3(0.12f * s, 0.2f, -0.08f), new Vector3(0.09f, 0.08f, 0.08f), Wool, emission: 0.35f);
            }
        }

        /// <summary>Sparrow: a little bird that flutters at the heir's head.</summary>
        private static void Sparrow(Frame f, Mount m)
        {
            var bird = Hang(f, m, "Flutter", m.Slot == Slot.Above ? new Vector3(-0.36f, -0.14f, 0.0f) : new Vector3(0, 0.22f, 0), new Vector3(0, 160, 0));
            var brown = Palette.Hex(0x9A6A3A);
            MBall(f, bird, Vector3.zero, new Vector3(0.13f, 0.12f, 0.18f), brown);
            MBall(f, bird, new Vector3(0, -0.02f, 0.03f), new Vector3(0.1f, 0.08f, 0.12f), Palette.Hex(0xF1E2C0));
            MBall(f, bird, new Vector3(0, 0.06f, 0.08f), new Vector3(0.09f, 0.09f, 0.09f), brown);
            MCone(f, bird, new Vector3(0, 0.06f, 0.14f), new Vector3(0.03f, 0.05f, 0.03f), Gold, new Vector3(90, 0, 0));
            for (int s = -1; s <= 1; s += 2)
            {
                MBall(f, bird, new Vector3(0.1f * s, 0.04f, -0.01f), new Vector3(0.16f, 0.02f, 0.09f), Palette.Hex(0x6B4426), new Vector3(0, 0, 25f * s));
                MBall(f, bird, new Vector3(0.035f * s, 0.08f, 0.12f), Vector3.one * 0.02f, Ink);
            }

            MBox(f, bird, new Vector3(0, 0.0f, -0.12f), new Vector3(0.06f, 0.015f, 0.1f), Palette.Hex(0x6B4426), new Vector3(-15, 0, 0));
            Float(f, bird.Parent);
        }

        /// <summary>Sparrow: small feathered wings on the back.</summary>
        private static void FeatherWings(Frame f, Mount m)
        {
            var light = Palette.Hex(0xF5F2FF);
            var blue = Palette.Hex(0xCDE9FF);
            float scale = m.Slot == Slot.Back ? 1f : 0.6f;
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 4; i++)
                {
                    float a = 20f + i * 22f;
                    var dir = Quaternion.Euler(0, 0, -a * s) * Vector3.up;
                    MPill(f, m, new Vector3(0.08f * s, 0.1f, 0.06f) + dir * (0.16f + i * 0.02f) * scale, new Vector3(0.07f, 0.17f - i * 0.02f, 0.02f) * scale, i % 2 == 0 ? light : blue,
                        new Vector3(0, 0, -a * s), 0.3f);
                }
            }
        }

        /// <summary>Virtuoso: a golden laurel wreath round the head or helmet.</summary>
        private static void Laurel(Frame f, Mount m)
        {
            float r = f.Gear == Headgear.Helmet ? 0.32f : 0.28f;
            var at = m;
            if (m.Slot == Slot.Crown) at.Origin = new Vector3(0, f.Gear == Headgear.Helmet ? 0.34f : f.Gear == Headgear.Hat ? 0.42f : 0.3f, -0.03f);
            for (int i = 0; i < 14; i++)
            {
                float a = (i / 14f) * Mathf.PI * 2f;
                if (Mathf.Cos(a) > 0.85f) continue;
                var dir = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                MBall(f, at, dir * r, new Vector3(0.09f, 0.04f, 0.05f), Gold, new Vector3(0, a * Mathf.Rad2Deg, i % 2 == 0 ? 30 : -30), 0.7f);
            }
        }

        /// <summary>Lost in Fog: a big question mark drifting over the head.</summary>
        private static void Question(Frame f, Mount m)
        {
            // Turned to read the right way round from behind, where the fight camera is.
            var q = Hang(f, m, "Question", m.Slot == Slot.Above ? Vector3.zero : new Vector3(0, 0.22f, 0), new Vector3(0, 180, 0));
            var c = Palette.Hex(0xE4E8F0);
            MArc(f, q, new Vector3(0, 0.1f, 0), new Vector2(0.13f, 0.11f), -90, 170, 8, new Vector2(0.06f, 0.06f), c);
            MBox(f, q, new Vector3(0.0f, -0.05f, 0), new Vector3(0.06f, 0.1f, 0.06f), c, emission: 0.5f);
            MBall(f, q, new Vector3(0, -0.18f, 0), Vector3.one * 0.08f, c, emission: 0.6f);
            Float(f, q.Parent);
        }

        /// <summary>Wildfire: a crown of flames.</summary>
        private static void FlameCrown(Frame f, Mount m)
        {
            float r = f.Gear == Headgear.Helmet ? 0.26f : 0.22f;
            for (int i = 0; i < 7; i++)
            {
                float a = (i / 7f) * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                float tall = 0.2f + (i % 2) * 0.1f;
                MCone(f, m, dir * r + new Vector3(0, tall * 0.5f - 0.04f, 0), new Vector3(0.12f, tall, 0.12f), i % 2 == 0 ? Ember : Flame, new Vector3(dir.z * -12f, 0, dir.x * 12f), 2.4f);
            }
        }

        /// <summary>Elder: a crescent moon that floats over the head.</summary>
        private static void Moon(Frame f, Mount m)
        {
            var moon = Hang(f, m, "Moon", Vector3.zero);
            var c = Palette.Hex(0xFFF2B0);
            MArc(f, moon, Vector3.zero, new Vector2(0.13f, 0.13f), 60, 300, 8, new Vector2(0.06f, 0.05f), c);
            MBall(f, moon, new Vector3(-0.12f, 0, 0), new Vector3(0.05f, 0.05f, 0.04f), c, emission: 1.2f);
            MBall(f, moon, new Vector3(0.18f, 0.12f, 0), Vector3.one * 0.04f, Color.white, emission: 2f);
            Float(f, moon.Parent);
        }

        /// <summary>Last Stand: a red war banner on a pole over the back.</summary>
        private static void WarBanner(Frame f, Mount m)
        {
            bool back = m.Slot == Slot.Back;
            var pole = new Vector3(-0.12f, back ? 0.5f : 0.2f, 0.1f);
            float tall = back ? 1.2f : 0.6f;
            MCan(f, m, pole, new Vector3(0.035f, tall * 0.5f, 0.035f), WoodDark);
            MBall(f, m, pole + new Vector3(0, tall * 0.5f, 0), Vector3.one * 0.07f, Gold, emission: 0.6f);
            var flag = Hang(f, m, "Banner", pole + new Vector3(0, tall * 0.5f - 0.06f, 0));
            var red = Palette.Hex(0xC8202E);
            MBox(f, flag, new Vector3(0.18f, -0.2f, 0), new Vector3(0.34f, 0.42f, 0.02f), red);
            MCone(f, flag, new Vector3(0.18f, -0.44f, 0), new Vector3(0.34f, 0.1f, 0.02f), red, new Vector3(0, 0, 180));
            MCan(f, flag, new Vector3(0.18f, -0.18f, 0.015f), new Vector3(0.14f, 0.01f, 0.14f), Gold, new Vector3(90, 0, 0), 0.4f);
            MBox(f, flag, new Vector3(0.18f, 0.0f, 0), new Vector3(0.36f, 0.03f, 0.03f), Gold, emission: 0.3f);
            Sway(f, flag.Parent, 5f, 0.6f, 0.6f);
        }

        /// <summary>Medium: three spirit candles orbiting the head.</summary>
        private static void SpiritCandles(Frame f, Mount m)
        {
            var orbit = f.Kit.Pivot(f.Head, "Orbit", new Vector3(0, f.HeadTop * 0.55f, -0.02f));
            var ring = On(orbit, Vector3.zero);
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f * Mathf.Deg2Rad;
                var at = new Vector3(Mathf.Sin(a) * 0.5f, 0.05f * i, Mathf.Cos(a) * 0.5f);
                MCan(f, ring, at, new Vector3(0.06f, 0.08f, 0.06f), Palette.Hex(0xE0F4FF), emission: 0.5f);
                MCone(f, ring, at + new Vector3(0, 0.13f, 0), new Vector3(0.05f, 0.1f, 0.05f), Spectral, emission: 2.6f);
            }

            Float(f, orbit);
        }

        /// <summary>Treasure Nose: a coin pouch with a golden rat poking out.</summary>
        private static void GoldenRat(Frame f, Mount m)
        {
            var pouch = Hang(f, m, "GoldPouch", new Vector3(0, -0.02f, 0.06f));
            MBall(f, pouch, new Vector3(0, -0.15f, 0), new Vector3(0.24f, 0.24f, 0.18f), Palette.Hex(0x6E2B3A));
            MRing(f, pouch, new Vector3(0, -0.05f, 0), new Vector3(0.12f, 0.4f, 0.12f), Gold, emission: 0.4f);
            for (int i = 0; i < 3; i++) MCan(f, pouch, new Vector3(-0.06f + i * 0.06f, -0.02f, 0.06f), new Vector3(0.06f, 0.01f, 0.06f), Gold, new Vector3(60, 0, 0), 0.8f);
            MBall(f, pouch, new Vector3(0.03f, 0.04f, 0.02f), new Vector3(0.11f, 0.1f, 0.12f), Gold, emission: 0.6f);
            MCone(f, pouch, new Vector3(0.03f, 0.03f, 0.1f), new Vector3(0.05f, 0.06f, 0.05f), Gold, new Vector3(90, 0, 0), 0.6f);
            for (int s = -1; s <= 1; s += 2) MBall(f, pouch, new Vector3(0.03f + 0.05f * s, 0.1f, 0.0f), new Vector3(0.06f, 0.06f, 0.02f), Gold, emission: 0.6f);
            Sway(f, pouch.Parent, 4f, 0.7f, 0.7f);
        }

        /// <summary>Charmer: a red rose held in the teeth.</summary>
        private static void RoseInTeeth(Frame f, Mount m)
        {
            if (m.Slot == Slot.Face)
            {
                var h = f.Head;
                float z = f.BeardStyle >= BeardStyle.Full ? 0.27f : 0.23f;
                f.Kit.Box(h, new Vector3(-0.04f, -0.025f, z), new Vector3(0.24f, 0.016f, 0.016f), LeafDark, new Vector3(0, 0, -8));
                f.Kit.Ball(h, new Vector3(-0.14f, -0.01f, z + 0.01f), new Vector3(0.1f, 0.1f, 0.09f), Palette.Hex(0xC8202E), emission: 0.25f);
                f.Kit.Ball(h, new Vector3(-0.13f, -0.04f, z + 0.03f), new Vector3(0.06f, 0.025f, 0.04f), Leaf);
                return;
            }

            Flower(f, m);
        }

        /// <summary>Scribe: a giant quill slung across the back, its nib dipped in ink.</summary>
        private static void GiantQuill(Frame f, Mount m)
        {
            bool back = m.Slot == Slot.Back;
            var quill = Hang(f, m, "Quill", back ? new Vector3(-0.1f, 0.0f, 0.1f) : Vector3.zero, new Vector3(0, 0, back ? -28f : 10f * m.Side));
            float s = back ? 1f : 0.55f;
            MPill(f, quill, new Vector3(0, 0.45f, 0) * s, new Vector3(0.2f, 0.42f, 0.03f) * s, Wool);
            MBox(f, quill, new Vector3(0, 0.45f, 0.01f) * s, new Vector3(0.015f, 0.84f, 0.02f) * s, Palette.Hex(0xD8D0C0));
            MCone(f, quill, new Vector3(0, -0.04f, 0) * s, new Vector3(0.04f, 0.12f, 0.04f) * s, Ink, new Vector3(0, 0, 180));
            if (back) Sway(f, quill.Parent, 2f, 0.4f, 0.3f);
        }

        /// <summary>Scribe: an open book floating over the head, its pages lit.</summary>
        private static void FloatingBook(Frame f, Mount m)
        {
            var book = Hang(f, m, "Book", new Vector3(0, 0.05f, 0), new Vector3(-20, 0, 0));
            var cover = Palette.Hex(0x2A2240);
            for (int s = -1; s <= 1; s += 2)
            {
                MBox(f, book, new Vector3(0.1f * s, 0, 0), new Vector3(0.2f, 0.015f, 0.26f), cover, new Vector3(0, 0, 12f * s));
                MBox(f, book, new Vector3(0.095f * s, 0.012f, 0), new Vector3(0.18f, 0.012f, 0.24f), Ivory, new Vector3(0, 0, 12f * s), 0.8f);
            }

            Float(f, book.Parent);
        }

        /// <summary>Second Sight: an eye sigil glowing on the back of the head, and the lamp burns violet.</summary>
        private static void ThirdEye(Frame f)
        {
            var h = f.Head;
            var violet = Palette.Hex(0xC08CFF);
            float z = f.Gear == Headgear.Helmet ? -0.36f : -0.3f;
            float y = f.Gear == Headgear.Helmet ? 0.22f : 0.18f;
            f.Kit.Ball(h, new Vector3(0, y, z), new Vector3(0.2f, 0.11f, 0.02f), violet, emission: 1.6f);
            f.Kit.Ball(h, new Vector3(0, y, z - 0.012f), new Vector3(0.07f, 0.07f, 0.02f), Palette.Hex(0x2A1040), emission: 0.4f);
            f.Kit.Ring(h, new Vector3(0, y, z + 0.005f), new Vector3(0.26f, 0.3f, 0.26f), violet, new Vector3(90, 0, 0), 1.2f);
        }

        /// <summary>Last Stand: ruby shards growing through the arms and the belt.</summary>
        private static void RubyShards(Frame f)
        {
            var ruby = Palette.Hex(0xE0243A);
            for (int s = -1; s <= 1; s += 2)
            {
                var arm = s > 0 ? f.WeaponArm : f.OffArm;
                var at = At(Slot.Arm, arm, new Vector3(f.ArmT * 0.5f * s, -f.ArmLen * 1.2f, -0.03f), new Vector3(0, 0, -60f * s), s, 0.6f * f.PropScale);
                CrystalCluster(f, at, s, ruby, 0.7f);
            }

            var hip = At(Slot.BeltBack, f.Body, new Vector3(f.BeltRx * 0.7f, f.BeltY, -f.BeltRz * 0.8f), new Vector3(-50, 0, -30), 1, 0.7f * f.PropScale);
            CrystalCluster(f, hip, 1, ruby, 0.8f);
        }
    }
}
