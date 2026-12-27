using GaliosDen.Core.Lineage;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// Second props for genes whose first one is worn on the face or the
    /// front: the fight camera sits behind the hero, so each of these genes
    /// also carries one thing with its own outline on the back or the belt.
    /// Kept narrower than the shoulders so the enemy stays in view.
    /// </summary>
    public sealed partial class HeroModelFactory
    {
        private static readonly Color Brass = Palette.Hex(0xC99A3A);
        private static readonly Color DusterPink = Palette.Hex(0xF29AC0);
        private static readonly Color BuoyOrange = Palette.Hex(0xF2622E);
        private static readonly Color GlassBlue = Palette.Hex(0xCFEFFF);
        private static readonly Color PanIron = Palette.Hex(0x34363D);

        /// <summary>How far behind the spine the outside of the cape (or the shirt) is.</summary>
        private static float BackZ(Frame f)
        {
            float cape = f.Spec.HeroClass == HeroClassId.Knight ? 0.09f : f.Spec.HeroClass == HeroClassId.Brute ? 0.06f : 0f;
            return f.TorsoD * 0.5f + 0.03f + cape;
        }

        /// <summary>Iron Gut: a small keg strapped across the shoulders, or hanging from the belt.</summary>
        private static void Keg(Frame f, Mount m)
        {
            bool back = m.Slot == Slot.Back;
            var at = m;
            if (!back)
            {
                at.Origin = MP(m, new Vector3(0, -0.16f, 0.02f));
                at.Scale *= 0.62f;
            }

            // On the back it hangs low on two straps, under the crest.
            float y = back ? -0.28f : 0.06f;
            MCan(f, at, new Vector3(0, y, 0.13f), new Vector3(0.3f, 0.19f, 0.3f), Wood, new Vector3(0, 0, 90));
            MBall(f, at, new Vector3(0, y, 0.13f), new Vector3(0.3f, 0.34f, 0.34f), Wood);
            for (int s = -1; s <= 1; s += 2)
            {
                MRing(f, at, new Vector3(0.12f * s, y, 0.13f), new Vector3(0.33f, 0.35f, 0.33f), Iron, new Vector3(0, 0, 90));
                MCan(f, at, new Vector3(0.19f * s, y, 0.13f), new Vector3(0.24f, 0.006f, 0.24f), WoodDark, new Vector3(0, 0, 90));
            }

            MCan(f, at, new Vector3(0.22f, y - 0.04f, 0.13f), new Vector3(0.05f, 0.04f, 0.05f), Brass, new Vector3(0, 0, 90), 0.2f);
            if (!back) return;
            for (int s = -1; s <= 1; s += 2) MBox(f, at, new Vector3(0.16f * s, 0.0f, 0.02f), new Vector3(0.05f, 0.52f, 0.025f), LeatherDark);
        }

        /// <summary>Squeamish: a feather duster stuck through the back of the belt, its pink head over the shoulder.</summary>
        private static void FeatherDuster(Frame f, Mount m)
        {
            var duster = m;
            duster.Scale *= 0.85f;
            // Up past the crest's bare side on the back of the belt.
            float side = m.Slot == Slot.BeltBack ? ClearOfCrest(f, 1f) : m.Side;
            var tilt = new Vector3(0, 0, -16f * side);
            var up = Quaternion.Euler(tilt) * Vector3.up;
            var root = new Vector3(m.Slot == Slot.BeltBack ? 0.13f * side : 0f, 0.02f, 0.08f);
            MCan(f, duster, root + up * 0.28f, new Vector3(0.04f, 0.3f, 0.04f), WoodDark, tilt);
            MCan(f, duster, root + up * 0.03f, new Vector3(0.06f, 0.04f, 0.06f), Gold, tilt, 0.3f);
            var head = root + up * 0.66f;
            for (int i = 0; i < 7; i++)
            {
                float a = i / 7f * Mathf.PI * 2f;
                var off = new Vector3(Mathf.Cos(a) * 0.08f, Mathf.Sin(a) * 0.1f + 0.02f, Mathf.Sin(a * 2f) * 0.03f);
                MBall(f, duster, head + off, new Vector3(0.14f, 0.16f, 0.12f), i % 2 == 0 ? DusterPink : Wool, tilt);
            }

            MBall(f, duster, head + new Vector3(0, 0.02f, 0.02f), new Vector3(0.16f, 0.2f, 0.14f), DusterPink, tilt);
        }

        /// <summary>Restless: a big hourglass swinging from the belt, always running out.</summary>
        private static void Hourglass(Frame f, Mount m)
        {
            var glass = Hang(f, m, "Hourglass", new Vector3(0, -0.03f, 0.08f + (m.Slot == Slot.BeltBack ? OverCape(f) : 0f)));
            MBox(f, glass, new Vector3(0, -0.02f, 0), new Vector3(0.03f, 0.06f, 0.03f), LeatherDark);
            MCan(f, glass, new Vector3(0, -0.07f, 0), new Vector3(0.2f, 0.02f, 0.2f), WoodDark);
            MCan(f, glass, new Vector3(0, -0.37f, 0), new Vector3(0.2f, 0.02f, 0.2f), WoodDark);
            for (int i = 0; i < 3; i++)
            {
                float a = i / 3f * Mathf.PI * 2f + 0.5f;
                MCan(f, glass, new Vector3(Mathf.Cos(a) * 0.085f, -0.22f, Mathf.Sin(a) * 0.085f), new Vector3(0.02f, 0.15f, 0.02f), Wood);
            }

            MCone(f, glass, new Vector3(0, -0.15f, 0), new Vector3(0.15f, 0.08f, 0.15f), GlassBlue, new Vector3(180, 0, 0), 0.4f);
            MCone(f, glass, new Vector3(0, -0.29f, 0), new Vector3(0.15f, 0.08f, 0.15f), GlassBlue, emission: 0.4f);
            MCone(f, glass, new Vector3(0, -0.33f, 0), new Vector3(0.12f, 0.045f, 0.12f), Gold, emission: 0.6f);
            MCone(f, glass, new Vector3(0, -0.12f, 0), new Vector3(0.06f, 0.03f, 0.06f), Gold, new Vector3(180, 0, 0), 0.6f);
            Sway(f, glass.Parent, 7f, 1.3f, 0.6f);
        }

        /// <summary>
        /// Old Soul: a crooked walking cane slung across the back over the cape,
        /// below the crest; at the hip it stands upright with prayer beads on the crook.
        /// </summary>
        private static void Cane(Frame f, Mount m)
        {
            var cane = m;
            cane.Scale *= 0.8f;
            bool across = m.Slot == Slot.BeltBack;
            float over = !across ? 0f : f.Spec.HeroClass == HeroClassId.Knight ? 0.12f : f.Spec.HeroClass == HeroClassId.Brute ? 0.08f : 0.03f;
            var tilt = new Vector3(0, 0, (across ? 52f : 14f) * m.Side);
            var up = Quaternion.Euler(tilt) * Vector3.up;
            var root = across ? new Vector3(0.32f * m.Side, -0.1f, 0.09f + over) : new Vector3(0, -0.22f, 0.09f);
            MCan(f, cane, root + up * 0.4f, new Vector3(0.07f, 0.44f, 0.07f), Wood, tilt);
            MCan(f, cane, root - up * 0.02f, new Vector3(0.08f, 0.04f, 0.08f), Gold, tilt, 0.1f);
            MCan(f, cane, root + up * 0.72f, new Vector3(0.085f, 0.025f, 0.085f), Gold, tilt, 0.1f);
            var top = root + up * 0.84f;
            var crook = top + Quaternion.Euler(tilt) * new Vector3(0.1f, 0, 0);
            MArc(f, cane, crook, new Vector2(0.1f, 0.1f), -20f, 180f, 8, new Vector2(0.066f, 0.066f), Wood, tilt);
            if (across) return;
            var beads = cane;
            beads.Origin = MP(cane, crook + Quaternion.Euler(tilt) * new Vector3(0.1f, -0.03f, 0));
            beads.Scale = cane.Scale * 0.8f;
            CharmBeads(f, beads);
        }

        /// <summary>Early Riser: a brass alarm clock with two bells, hung from the belt.</summary>
        private static void AlarmClock(Frame f, Mount m)
        {
            var clock = Hang(f, m, "Clock", new Vector3(0, -0.04f, 0.08f + (m.Slot == Slot.BeltBack ? OverCape(f) * 0.6f : 0f)));
            var face = new Vector3(0, -0.16f, 0);
            MCan(f, clock, face, new Vector3(0.24f, 0.05f, 0.24f), Brass, new Vector3(90, 0, 0), 0.25f);
            MCan(f, clock, face + new Vector3(0, 0, 0.05f), new Vector3(0.19f, 0.005f, 0.19f), Ivory, new Vector3(90, 0, 0));
            MCan(f, clock, face + new Vector3(0, 0, -0.05f), new Vector3(0.19f, 0.005f, 0.19f), Ivory, new Vector3(90, 0, 0));
            for (int z = -1; z <= 1; z += 2)
            {
                MBox(f, clock, face + new Vector3(0.0f, 0.035f, 0.058f * z), new Vector3(0.016f, 0.07f, 0.006f), Ink);
                MBox(f, clock, face + new Vector3(0.025f, 0.0f, 0.058f * z), new Vector3(0.05f, 0.014f, 0.006f), Ink, new Vector3(0, 0, -20));
            }

            for (int s = -1; s <= 1; s += 2)
            {
                MBall(f, clock, face + new Vector3(0.08f * s, 0.13f, 0), new Vector3(0.1f, 0.08f, 0.1f), Gold, new Vector3(0, 0, -25f * s), 0.4f);
                MBall(f, clock, face + new Vector3(0.08f * s, -0.12f, 0), Vector3.one * 0.04f, Brass);
            }

            MBox(f, clock, face + new Vector3(0, 0.15f, 0), new Vector3(0.02f, 0.06f, 0.02f), Brass);
            Sway(f, clock.Parent, 5f, 0.9f, 0.6f);
        }

        /// <summary>Glutton: a frying pan slung on the back, handle up past the shoulder.</summary>
        private static void FryingPan(Frame f, Mount m)
        {
            bool back = m.Slot == Slot.Back;
            var pan = m;
            if (!back)
            {
                pan.Origin = MP(m, new Vector3(0, -0.2f, 0.02f));
                pan.Scale *= 0.6f;
            }

            // Below the crest; the handle passes beside it.
            var disc = new Vector3(0, back ? -0.3f : -0.04f, 0.1f);
            MCan(f, pan, disc, new Vector3(0.42f, 0.025f, 0.42f), PanIron, new Vector3(90, 0, 0));
            MRing(f, pan, disc + new Vector3(0, 0, 0.02f), new Vector3(0.4f, 0.45f, 0.4f), Iron, new Vector3(90, 0, 0));
            // A fried egg still in it: white and a yolk, for the fight camera.
            MBall(f, pan, disc + new Vector3(0.04f, 0.02f, 0.03f), new Vector3(0.2f, 0.16f, 0.025f), Ivory);
            MBall(f, pan, disc + new Vector3(0.05f, 0.03f, 0.045f), new Vector3(0.08f, 0.08f, 0.03f), Palette.Hex(0xFFB020), emission: 0.3f);
            var tilt = new Vector3(0, 0, -30f * (back ? ClearOfCrest(f, 1f) : m.Side));
            var up = Quaternion.Euler(tilt) * Vector3.up;
            MBox(f, pan, disc + up * 0.36f + new Vector3(0, 0, -0.01f), new Vector3(0.05f, 0.3f, 0.035f), WoodDark, tilt);
            MBox(f, pan, disc + up * 0.21f, new Vector3(0.05f, 0.04f, 0.04f), Iron, tilt);
        }

        /// <summary>Seasick: a life ring slung over the back.</summary>
        private static void LifeRing(Frame f, Mount m)
        {
            bool back = m.Slot == Slot.Back;
            var ring = m;
            if (!back)
            {
                ring.Origin = MP(m, new Vector3(0, -0.18f, 0.02f));
                ring.Scale *= 0.6f;
            }

            // It frames the crest.
            var at = new Vector3(back && f.Spec.HeroClass == HeroClassId.Duelist ? 0.16f : 0f, back ? 0.03f : -0.04f, 0.1f);
            MRing(f, ring, at, new Vector3(0.44f, 0.6f, 0.44f), BuoyOrange, new Vector3(90, 0, 0));
            for (int i = 0; i < 4; i++)
            {
                float a = (45f + i * 90f) * Mathf.Deg2Rad;
                MBox(f, ring, at + new Vector3(Mathf.Cos(a) * 0.22f, Mathf.Sin(a) * 0.22f, 0.005f), new Vector3(0.1f, 0.075f, 0.08f), Wool, new Vector3(0, 0, a * Mathf.Rad2Deg + 90f));
            }

            MBox(f, ring, at + new Vector3(0, 0.25f, -0.02f), new Vector3(0.05f, 0.2f, 0.02f), Palette.Hex(0xC9A66B));
        }

        /// <summary>Shaky Hands: a wooden splint bound along the weapon forearm, sticking out past the elbow.</summary>
        private static void Splint(Frame f, Transform arm)
        {
            var k = f.Kit;
            float len = f.ArmLen;
            for (int s = -1; s <= 1; s += 2)
            {
                k.Box(arm, new Vector3(f.ArmT * 0.55f * s, -len * 1.45f, 0), new Vector3(0.035f, len * 1.3f, f.ArmT * 0.7f), Wood);
            }

            for (int i = 0; i < 3; i++)
            {
                k.Ring(arm, new Vector3(0, -len * (1.0f + i * 0.38f), 0), new Vector3(f.ArmT * 1.65f, 0.5f, f.ArmT * 1.4f), Wool);
            }
        }
    }
}
