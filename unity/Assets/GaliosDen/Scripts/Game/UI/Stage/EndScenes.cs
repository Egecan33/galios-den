using System.Collections.Generic;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Game.Art;
using GaliosDen.Game.Characters;
using UnityEngine;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The two pictures a descent ends on. FALLEN: the heir's own helmet and
    /// weapon on a small cairn in the den, a headstone the floor and the killer
    /// are cut into, and one candle. ESCAPED: the heir walks out of the den's
    /// mouth into the morning with the gold over a shoulder, a purse or a sack
    /// by how much it is.
    /// </summary>
    public static class EndScenes
    {
        /// <summary>The middle of the headstone's face, where the screen lays the carved words, and how wide the face is.</summary>
        public static readonly Vector3 StoneFace = new Vector3(-0.1f, 1.36f, 0.5f);

        public const float StoneWidth = 1.5f;

        /// <summary>The two lights far back in the dark, just clear of the stone's head.</summary>
        private const float EyesY = 3.75f;

        private static Mesh Headstone => ShapeMeshes.Slab("GD_StageHeadstone", new[]
        {
            new Vector2(-0.5f, -0.5f), new Vector2(0.5f, -0.5f), new Vector2(0.5f, 0.2f), new Vector2(0.44f, 0.34f),
            new Vector2(0.3f, 0.45f), new Vector2(0.12f, 0.5f), new Vector2(-0.12f, 0.5f), new Vector2(-0.3f, 0.45f),
            new Vector2(-0.44f, 0.34f), new Vector2(-0.5f, 0.2f),
        });

        // ---------- Fallen ----------

        public static void Grave(SceneStage stage, HeroClassId heroClass, GearLook? helmet, GearLook? weapon, Color crest)
        {
            var mood = StageMood.Den;
            mood.Back = Palette.Hex(0x0E0918);
            mood.AmbientTop = Palette.Hex(0x51457A);
            mood.AmbientBottom = Palette.Hex(0x2B2140);
            mood.Key = new Color(0.74f, 0.76f, 1f);
            mood.KeyIntensity = 0.62f;
            mood.KeyEuler = new Vector3(52f, -28f, 0f);
            mood.Corner = 0.3f;
            if (!stage.Begin(mood)) return;
            var s = new StageKit(stage);
            var k = s.K;
            var p = s.Still;
            var stone = Palette.Hex(0x6B6480);
            var stoneDark = Palette.Hex(0x494160);

            // The place: paving, a broken arch behind, and far back in the dark the two eyes that saw it.
            s.Flags(p, new Vector3(0, 0, 0.7f), 11, 8, 1.05f, Palette.Hex(0x4A4260), Palette.Hex(0x5B526F), 11);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 2.55f;
                k.Box(p, new Vector3(x, 1.9f, 3.2f), new Vector3(0.95f, 4.0f, 0.95f), stoneDark);
                for (int c = 0; c < 5; c++) k.Solid(p, GalioShapes.Block, new Vector3(x + side * 0.02f * c, 0.36f + c * 0.8f, 2.72f), new Vector3(1.06f, 0.74f, 0.22f), Color.Lerp(stoneDark, stone, 0.25f + 0.2f * (c % 2)));
                k.Solid(p, GalioShapes.Block, new Vector3(x, 4.0f, 2.95f), new Vector3(1.3f, 0.3f, 1.2f), stone);
                k.Box(p, new Vector3(side * 5.4f, 2.4f, 3.9f), new Vector3(4.7f, 5.4f, 0.8f), Palette.Hex(0x2C2540));
            }

            k.Solid(p, GalioShapes.Arch, new Vector3(0, 4.9f, 3.1f), new Vector3(6.4f, 3.0f, 0.9f), Color.Lerp(stoneDark, stone, 0.35f));
            k.Box(p, new Vector3(0, 2.8f, 9f), new Vector3(9f, 8f, 0.2f), Palette.Hex(0x0B0714));
            for (int side = -1; side <= 1; side += 2)
            {
                var eye = k.LiveShine(s.Live, MeshFactory.Quad, new Vector3(0.62f * side, EyesY, 8f), new Vector3(1.0f, 0.34f, 1f), Palette.GalioSigil.WithAlpha(0.6f));
                stage.Moves.Pulse(eye.GetComponent<Renderer>(), Palette.GalioSigil.WithAlpha(0.6f), 0.5f, 0.5f, side * 0.2f);
                k.Shine(p, MeshFactory.Quad, new Vector3(0.62f * side, EyesY, 8.1f), new Vector3(2.1f, 0.9f, 1f), Palette.GalioSigil.WithAlpha(0.12f));
            }

            // Pale light through a hole in the vault, straight onto the stone.
            k.Shine(p, WorldMeshes.Shaft, new Vector3(-0.15f, 0.1f, 1.5f), new Vector3(3.1f, 5.4f, 1f), new Color(0.6f, 0.62f, 1f, 0.34f), new Vector3(0, 0, -7f));
            k.Pool(p, new Vector3(-0.1f, 0.03f, 0.2f), 5.2f, new Color(0.55f, 0.55f, 0.95f, 0.2f));

            // The headstone, leaning a hand's breadth, with a plinth and a dressed edge.
            var head = k.Pivot(p, "Headstone", new Vector3(-0.1f, 0f, 0.72f), new Vector3(-3f, 0f, 0f));
            k.Solid(head, GalioShapes.Block, new Vector3(0, 0.16f, 0.02f), new Vector3(2.2f, 0.36f, 0.62f), stoneDark);
            k.Solid(head, Headstone, new Vector3(0, 1.28f, 0.05f), new Vector3(1.94f, 2.06f, 0.34f), stoneDark);
            k.Solid(head, Headstone, new Vector3(0, 1.28f, -0.05f), new Vector3(1.74f, 1.86f, 0.3f), Palette.Hex(0x8A82A0));
            // The family's diamond at the top of the face, over the words.
            k.Box(head, new Vector3(0, 1.98f, -0.2f), new Vector3(0.17f, 0.17f, 0.05f), crest, new Vector3(0, 0, 45f), 0.12f);
            k.Box(head, new Vector3(-0.32f, 1.98f, -0.2f), new Vector3(0.28f, 0.025f, 0.03f), stoneDark);
            k.Box(head, new Vector3(0.32f, 1.98f, -0.2f), new Vector3(0.28f, 0.025f, 0.03f), stoneDark);
            // Moss on the shoulder and a crack that runs down from the other.
            k.Solid(head, GalioShapes.Lump, new Vector3(-0.72f, 1.92f, -0.02f), new Vector3(0.5f, 0.2f, 0.42f), Palette.Hex(0x56704E), new Vector3(0, 0, 28f));
            k.Solid(head, GalioShapes.Lump, new Vector3(-0.9f, 0.42f, -0.2f), new Vector3(0.46f, 0.16f, 0.3f), Palette.Hex(0x4B6448));
            k.Box(head, new Vector3(0.7f, 1.74f, -0.205f), new Vector3(0.03f, 0.34f, 0.02f), stoneDark, new Vector3(0, 0, -24f));
            k.Box(head, new Vector3(0.62f, 1.5f, -0.205f), new Vector3(0.025f, 0.2f, 0.02f), stoneDark, new Vector3(0, 0, 18f));
            k.Shadow(p, new Vector3(0, 0.03f, 0.6f), 4.2f, 0.62f);

            // The cairn in front of it.
            s.Cairn(p, new Vector3(0.05f, 0.02f, -0.32f), new Vector3(2.5f, 0.5f, 1.3f), Palette.Hex(0x57506C), Palette.Hex(0x7C738C), 46, 5);
            s.Tuft(p, new Vector3(-1.55f, 0f, 0.05f), 0.34f, Palette.Hex(0x4F6A56));
            s.Tuft(p, new Vector3(1.75f, 0f, 0.75f), 0.42f, Palette.Hex(0x4F6A56), 5);

            // The weapon, point down in the stones, a strip of the family's cloth on the grip.
            var blade = weapon ?? StageKit.Plain(GearSlot.Weapon, heroClass);
            bool polearm = blade.Key == "spear";
            bool heavy = blade.Key == "axe" || blade.Key == "hammer" || blade.Key == "whip";
            float length = polearm ? 2.7f : blade.Key == "dagger" ? 1.15f : 1.85f;
            // Blades stand point down in the stones; an axe, a maul, a spear and a whip rest head up. The prop comes turned by 24 degrees.
            bool up = polearm || heavy;
            s.Gear(s.Live, blade, new Vector3(1.52f, length * (up ? 0.5f : 0.42f) + 0.1f, 0.05f), length, new Vector3(up ? -5f : 5f, 180f, up ? 32f : 211f));

            // The helmet, set down on the stones the way it came off.
            var helm = helmet ?? StageKit.Plain(GearSlot.Helm, heroClass);
            s.Gear(s.Live, helm, new Vector3(-0.72f, 0.72f, -0.72f), 0.86f, new Vector3(-6f, 152f, 9f));

            // One candle burning, two that have gone out.
            s.Candle(p, new Vector3(0.36f, 0.42f, -0.86f), 0.34f, 0.15f, true, 5.2f, 1.7f);
            s.Candle(p, new Vector3(0.64f, 0.3f, -0.98f), 0.16f, 0.13f, false);
            s.Candle(p, new Vector3(-1.5f, 0.0f, -0.62f), 0.2f, 0.15f, false);
            k.Pool(p, new Vector3(0.36f, 0.05f, -0.95f), 3.2f, Palette.Torch.WithAlpha(0.26f));
            k.Shine(p, MeshFactory.Quad, new Vector3(0.1f, 1.1f, 0.44f), new Vector3(1.7f, 1.6f, 1f), Palette.Flame.WithAlpha(0.12f));

            stage.Fx.Motes(s.Live, new Vector3(-0.1f, 1.9f, 0.4f), new Vector3(3.2f, 3.2f, 1.6f), new Color(0.75f, 0.78f, 1f, 0.5f), 7f, 0.05f);
            s.Mist(new Vector3(0, 0.2f, 1.7f), new Vector2(5.5f, 0.9f), new Color(0.45f, 0.4f, 0.7f, 0.16f));
            s.Finish();
            stage.Drift = 0.16f;
        }

        /// <summary>The camera for a picture of this shape: the stone stays whole whatever the screen leaves for it.</summary>
        public static void FrameGrave(SceneStage stage, float aspect)
        {
            // Wide pictures (short phones) hold the height, tall ones the width.
            float tall = Mathf.InverseLerp(2.2f, 1.1f, aspect);
            // The banner lies over the picture's foot, so a low picture keeps the stone in its upper part.
            stage.Look(new Vector3(0.1f, Mathf.Lerp(1.5f, 1.75f, tall), Mathf.Lerp(-6.6f, -7.6f, tall)), new Vector3(0.1f, Mathf.Lerp(0.82f, 1.12f, tall), 0.2f), Mathf.Lerp(26f, 28f, tall));
        }

        // ---------- Escaped ----------

        /// <summary>The walk out: where the heir starts, in the dark of the mouth, and where the sun is met.</summary>
        private static readonly Vector3 WalkFrom = new Vector3(-2.2f, 0.42f, 2.8f);

        private static readonly Vector3 WalkTo = new Vector3(0.55f, 0f, -0.3f);

        private const float WalkSeconds = 2.6f;

        public static void Morning(SceneStage stage, HeroSpec heir, IReadOnlyList<GearItem> loadout, int gold, Color crest)
        {
            var mood = new StageMood
            {
                Back = Palette.Hex(0xF2B98A),
                AmbientTop = Palette.Hex(0x8C7AA8),
                AmbientBottom = Palette.Hex(0x5C4A5E),
                Rim = Palette.Hex(0xFFD79A),
                Key = new Color(1f, 0.87f, 0.7f),
                KeyIntensity = 0.92f,
                KeyEuler = new Vector3(26f, -52f, 0f),
                Corner = 0.12f,
            };
            if (!stage.Begin(mood)) return;
            var s = new StageKit(stage);
            var k = s.K;
            var p = s.Still;

            s.Sky(70f, new[] { -14f, 3f, 9f, 18f, 32f, 52f }, new[]
            {
                Palette.Hex(0xFFD9A0), Palette.Hex(0xFFCB94), Palette.Hex(0xF7A88E), Palette.Hex(0xC98AA6), Palette.Hex(0x8C7BB4), Palette.Hex(0x5F5A9A),
            });
            s.Disc(new Vector3(15.5f, 9.4f, 62f), 5.6f, Palette.Hex(0xFFF3CF), 0.2f);

            // Hills going back into the light, each paler than the one before it.
            Color[] hills = { Palette.Hex(0xE3A493), Palette.Hex(0xBC8494), Palette.Hex(0x8C6A88) };
            for (int row = 0; row < 3; row++)
            {
                float z = 50f - row * 13f;
                for (int i = -3; i <= 3; i++)
                {
                    float x = i * (13f - row * 2f) + row * 3.5f;
                    float h = 7.5f - row * 1.5f + Mathf.Sin(i * 2.3f + row) * 2.2f;
                    k.Solid(p, GalioShapes.Finial, new Vector3(x, h * 0.5f - 3.2f, z), new Vector3(15f, h, 9f), hills[row], new Vector3(0, i * 23f + 20f, 0), 0.16f - row * 0.04f);
                }
            }

            s.Mist(new Vector3(6f, 0.4f, 30f), new Vector2(46f, 6f), new Color(1f, 0.86f, 0.7f, 0.34f), 2);

            // The meadow slopes down from the den's door toward the sun.
            var grass = Palette.Hex(0x7F8A5C);
            k.Prism(p, 16, new Vector3(0, -0.55f, 9f), new Vector3(46f, 1.1f, 36f), grass);
            k.Solid(p, GalioShapes.Lump, new Vector3(-4.6f, -0.2f, 6f), new Vector3(11f, 2.6f, 11f), Color.Lerp(grass, Palette.Hex(0x5E6A52), 0.5f));
            for (int i = 0; i < 9; i++)
            {
                float t = i / 8f;
                var at = Vector3.Lerp(new Vector3(-1.75f, 0.2f, 2.2f), new Vector3(1.6f, 0.0f, -2.3f), t) + new Vector3(Mathf.Sin(i * 2.1f) * 0.12f, 0.01f, 0);
                k.Prism(p, 6, at, new Vector3(1.0f, 0.08f, 0.62f), Color.Lerp(Palette.Hex(0xA9917F), Palette.Hex(0x8C7A74), (i % 3) * 0.4f), new Vector3(0, i * 37f, 0));
            }

            var random = new System.Random(21);
            for (int i = 0; i < 34; i++)
            {
                var at = new Vector3(-5.5f + 11f * (float)random.NextDouble(), 0f, -2.4f + 9f * (float)random.NextDouble());
                if (Mathf.Abs(at.x - Mathf.Lerp(1.6f, -1.75f, Mathf.InverseLerp(-2.3f, 2.2f, at.z))) < 0.8f) continue;
                if (at.x < -0.4f && at.z > 1.2f) continue;
                s.Tuft(p, at, 0.2f + 0.2f * (float)random.NextDouble(), Color.Lerp(grass, Palette.Hex(0xB9B06A), (float)random.NextDouble() * 0.7f));
                if (i % 5 == 0) k.Ball(p, at + new Vector3(0.12f, 0.3f, -0.1f), Vector3.one * 0.09f, i % 2 == 0 ? Palette.Hex(0xF5E6C8) : Palette.Hex(0xF08A8A), default, 0.2f);
            }

            s.Fir(p, new Vector3(4.4f, -0.1f, 7.5f), 3.6f, Palette.Hex(0x4F6A5C), Palette.Hex(0xA8946A));
            s.Fir(p, new Vector3(5.9f, -0.1f, 9.5f), 4.4f, Palette.Hex(0x5A7062), Palette.Hex(0xB69C72));
            s.Fir(p, new Vector3(3.2f, -0.1f, 11.5f), 3.2f, Palette.Hex(0x6B7A6C), Palette.Hex(0xC3A67E));

            Mouth(s, new Vector3(-2.35f, 0.2f, 3.5f));

            // Doves going up, disturbed by the door.
            for (int i = 0; i < 3; i++)
            {
                var bird = k.Pivot(s.Live, "Bird", new Vector3(2.2f + i * 0.9f, 4.1f + i * 0.35f, 11f + i), new Vector3(0, 0, 12f - i * 9f));
                for (int side = -1; side <= 1; side += 2)
                {
                    var wing = k.Pivot(bird, "Wing", Vector3.zero, new Vector3(0, 0, side * 22f));
                    k.LiveSolid(wing, GalioShapes.Block, new Vector3(side * 0.16f, 0, 0), new Vector3(0.32f, 0.03f, 0.13f), Palette.Hex(0xFFF4E2), default, 0.3f);
                    stage.Moves.Sway(wing, Vector3.forward, 30f * side, 9f + i, i);
                }

                stage.Moves.Bob(bird, 0.35f, 0.7f, i * 1.3f);
            }

            // The heir, and what comes home over the shoulder.
            var walker = k.Pivot(s.Live, "Heir", Motion.Reduced ? WalkTo : WalkFrom, new Vector3(0, 128f, 0));
            var model = stage.Cast.Heroes.Build(walker, heir);
            if (loadout != null && loadout.Count > 0) model.Wear(loadout);
            Sack(s, model.Rig, gold, crest);
            var shade = k.LiveHaze(s.Live, MeshFactory.Quad, WalkTo + new Vector3(-0.7f, 0.05f, -0.25f), new Vector3(2.9f, 1.0f, 1f), new Color(0.22f, 0.12f, 0.3f, 0.5f), new Vector3(90f, 24f, 0));

            var rig = model.Rig;
            float walked = Motion.Reduced ? WalkSeconds : 0f;
            stage.Ticked += dt =>
            {
                if (walker == null) return;
                if (Motion.Reduced) walked = WalkSeconds;
                else walked += dt;
                float t = Mathf.Clamp01(walked / WalkSeconds);
                float eased = 1f - (1f - t) * (1f - t);
                var at = Vector3.Lerp(WalkFrom, WalkTo, eased);
                at.y = Mathf.Lerp(WalkFrom.y, 0f, Mathf.Clamp01(eased * 1.8f));
                walker.localPosition = at;
                rig.walk = Mathf.Clamp01((1f - t) * 3.2f);
                if (shade != null) shade.localPosition = new Vector3(at.x - 0.7f, 0.05f, at.z - 0.25f);
            };

            stage.Fx.Motes(s.Live, new Vector3(0.6f, 1.6f, 1f), new Vector3(6f, 3f, 3f), new Color(1f, 0.86f, 0.55f, 0.55f), 9f, 0.06f);
            k.Shine(p, WorldMeshes.Shaft, new Vector3(5.4f, -1.5f, 6f), new Vector3(3.4f, 13f, 1f), new Color(1f, 0.82f, 0.55f, 0.16f), new Vector3(0, 0, 58f));
            k.Shine(p, WorldMeshes.Shaft, new Vector3(5.2f, -0.6f, 5.4f), new Vector3(2.2f, 13f, 1f), new Color(1f, 0.82f, 0.55f, 0.13f), new Vector3(0, 0, 44f));
            s.Finish();
            stage.Drift = 0.18f;
        }

        /// <summary>The den's way out: stepped blocks round a dark doorway in the hillside, with his sigil gone dim and the last lamplight behind.</summary>
        private static void Mouth(StageKit s, Vector3 at)
        {
            var k = s.K;
            var p = k.Pivot(s.Still, "Mouth", at, new Vector3(0, -20f, 0));
            var stone = Color.Lerp(Palette.GalioStone, Palette.Hex(0xC9A08E), 0.35f);
            var light = Color.Lerp(Palette.GalioStoneLight, Palette.Hex(0xE8C0A0), 0.4f);
            var dark = Palette.GalioStoneDark;
            for (int side = -1; side <= 1; side += 2)
            {
                for (int c = 0; c < 4; c++)
                {
                    k.Solid(p, GalioShapes.Block, new Vector3(side * (1.25f + (c % 2) * 0.06f), 0.36f + c * 0.7f, 0f), new Vector3(0.86f, 0.68f, 1.0f), Color.Lerp(stone, light, (c + side) % 2 == 0 ? 0.5f : 0f));
                }

                k.Rock(p, side + 2, new Vector3(side * 2.3f, 0.5f, 0.3f), new Vector3(1.9f, 1.7f, 1.8f), Color.Lerp(StageKit.RockLight, dark, 0.4f), new Vector3(0, side * 40f, 0));
                k.Rock(p, side + 3, new Vector3(side * 1.95f, 2.4f, 0.8f), new Vector3(1.9f, 1.8f, 2f), Color.Lerp(StageKit.RockLight, Palette.Hex(0x9C8A78), 0.4f), new Vector3(0, side * 70f, 0));
                k.Box(p, new Vector3(side * 0.66f, 2.72f, -0.55f), new Vector3(0.5f, 0.1f, 0.05f), Palette.GalioSigil, new Vector3(0, 0, side * 10f), 0.2f);
            }

            k.Solid(p, GalioShapes.Block, new Vector3(0, 3.0f, 0f), new Vector3(3.6f, 0.74f, 1.14f), light);
            k.Solid(p, GalioShapes.Block, new Vector3(0, 3.58f, 0.2f), new Vector3(2.4f, 0.48f, 1.0f), stone);
            k.Solid(p, GalioShapes.Block, new Vector3(0, 3.95f, 0.35f), new Vector3(1.2f, 0.36f, 0.9f), light);
            for (int i = -1; i <= 1; i++) k.Solid(p, GalioShapes.Finial, new Vector3(i * 0.5f, 2.52f, -0.25f), new Vector3(0.36f, 0.4f, 0.3f), Palette.Hex(0xF0CDB8), new Vector3(180f, 45f, 0));
            k.Box(p, new Vector3(0, 1.4f, 1.3f), new Vector3(2.2f, 2.8f, 0.1f), Palette.Hex(0x1C1226));
            for (int side = -1; side <= 1; side += 2) k.Box(p, new Vector3(side * 0.86f, 1.4f, 0.9f), new Vector3(0.1f, 2.8f, 0.9f), Palette.Hex(0x33243C));
            k.Box(p, new Vector3(0, 0.06f, 0.4f), new Vector3(1.7f, 0.2f, 1.7f), dark);
            k.Solid(p, GalioShapes.Block, new Vector3(0, 0.0f, -0.65f), new Vector3(2.3f, 0.2f, 0.6f), light);
            k.Shine(p, MeshFactory.Quad, new Vector3(0, 0.95f, 1.2f), new Vector3(1.9f, 2.2f, 1f), Palette.Torch.WithAlpha(0.4f));
            k.Solid(p, GalioShapes.Lump, new Vector3(-0.8f, 4.0f, 0.2f), new Vector3(1.2f, 0.3f, 0.8f), Palette.Hex(0x7C8A58));
            k.Solid(p, GalioShapes.Lump, new Vector3(1.2f, 3.42f, -0.1f), new Vector3(0.9f, 0.2f, 0.7f), Palette.Hex(0x7C8A58));
        }

        /// <summary>The gold: a purse at a hundred, a sack that bends the back at a thousand.</summary>
        private static void Sack(StageKit s, CharacterRig rig, int gold, Color crest)
        {
            if (gold <= 0 || rig == null || rig.body == null) return;
            var k = s.K;
            float size = Mathf.Lerp(0.55f, 1.15f, Mathf.InverseLerp(40f, 1400f, gold));
            var sack = k.Pivot(rig.body, "Gold", new Vector3(-0.3f, 0.7f + size * 0.1f, -0.44f - size * 0.3f), new Vector3(-10f, 0f, 14f));
            var still = k.Pivot(sack, "Cloth", Vector3.zero);
            var cloth = Palette.Hex(0xB58A5C);
            k.Solid(still, GalioShapes.Lump, new Vector3(0, -size * 0.1f, 0), new Vector3(size * 1.05f, size * 1.0f, size * 0.92f), cloth);
            k.Solid(still, GalioShapes.Lump, new Vector3(size * 0.12f, -size * 0.28f, -size * 0.05f), new Vector3(size * 0.95f, size * 0.7f, size * 0.95f), Color.Lerp(cloth, Color.black, 0.12f));
            k.Can(still, new Vector3(0, size * 0.4f, 0), new Vector3(size * 0.34f, size * 0.06f, size * 0.34f), crest);
            k.Cone(still, new Vector3(0, size * 0.55f, 0), new Vector3(size * 0.6f, size * 0.26f, size * 0.6f), cloth, new Vector3(180f, 0, 0));
            var random = new System.Random(4);
            for (int i = 0; i < 7; i++)
            {
                float a = i / 7f * Mathf.PI * 2f;
                s.Coin(still, new Vector3(Mathf.Cos(a) * size * 0.15f, size * (0.66f + (float)random.NextDouble() * 0.08f), Mathf.Sin(a) * size * 0.15f), size * 0.24f, new Vector3((float)random.NextDouble() * 60f - 30f, i * 50f, (float)random.NextDouble() * 60f - 30f));
            }

            s.Stage.Bake(still);
            var glint = k.LiveShine(sack, MeshFactory.Quad, new Vector3(0, size * 0.72f, 0), Vector3.one * size * 0.8f, Palette.Hex(0xFFD76A).WithAlpha(0.55f));
            s.Stage.Moves.Pulse(glint.GetComponent<Renderer>(), Palette.Hex(0xFFD76A).WithAlpha(0.55f), 0.5f, 2.6f, 0f);
        }

        public static void FrameMorning(SceneStage stage, float aspect)
        {
            float tall = Mathf.InverseLerp(2.2f, 1.1f, aspect);
            stage.Look(new Vector3(0.6f, Mathf.Lerp(1.5f, 1.7f, tall), Mathf.Lerp(-6.6f, -7.6f, tall)), new Vector3(0.1f, Mathf.Lerp(1.02f, 1.4f, tall), 1f), Mathf.Lerp(33f, 34f, tall));
        }
    }
}
