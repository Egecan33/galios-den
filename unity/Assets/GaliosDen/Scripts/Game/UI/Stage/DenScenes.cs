using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using GaliosDen.Game.Characters;
using GaliosDen.Game.World;
using UnityEngine;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The small pictures between two fights: the gate with its two ways, and one
    /// for each den event, showing the thing the card talks about. They are wide
    /// and low, so what matters stands in the middle two metres and the room
    /// carries on to both sides.
    /// </summary>
    public static class DenScenes
    {
        /// <summary>The camera every one of them is seen through: three metres of height, whatever the width.</summary>
        public static void Frame(SceneStage stage, float height = 2.9f, float aim = 1.2f)
        {
            const float back = 9f;
            float fov = 2f * Mathf.Atan(height * 0.5f / back) * Mathf.Rad2Deg;
            stage.Look(new Vector3(0f, aim + 0.75f, -back), new Vector3(0f, aim, 0f), fov);
        }

        /// <summary>The colour of the light that comes up from a part of the den.</summary>
        public static Color GlowOf(BiomeId biome)
        {
            switch (biome)
            {
                case BiomeId.Crypt: return Palette.Hex(0x8FA8FF);
                case BiomeId.HexLibrary: return Palette.Hex(0xB26BFF);
                case BiomeId.OssuaryForge: return Palette.Hex(0xFF7A32);
                case BiomeId.ShadowCourt: return Palette.Hex(0x6F86FF);
                default: return Palette.Hex(0xE03A50);
            }
        }

        private static StageKit Room(SceneStage stage, Color light, float lit = 0.5f)
        {
            var mood = StageMood.Den;
            mood.Back = Color.Lerp(Palette.Hex(0x120C1C), light, 0.06f);
            mood.AmbientTop = Color.Lerp(Palette.Hex(0x5A4C7A), light, 0.12f);
            mood.AmbientBottom = Color.Lerp(Palette.Hex(0x33263F), light, 0.1f);
            mood.Rim = Color.Lerp(light, Color.white, 0.3f);
            mood.KeyIntensity = lit;
            mood.Corner = 0.3f;
            if (!stage.Begin(mood)) return null;
            stage.Drift = 0.1f;
            return new StageKit(stage);
        }

        /// <summary>Paving and a wall of dressed blocks between columns, wider than any picture.</summary>
        private static void Hall(StageKit s, Color wall, float depth = 2.6f, bool openMiddle = false)
        {
            var k = s.K;
            var p = s.Still;
            var light = Color.Lerp(wall, Color.white, 0.16f);
            var dark = Color.Lerp(wall, Palette.Hex(0x140D20), 0.45f);
            s.Flags(p, new Vector3(0, 0, 0.6f), 15, 5, 1.05f, dark, Color.Lerp(dark, wall, 0.6f), 7);
            var random = new System.Random(3);
            for (int row = 0; row < 5; row++)
            {
                for (int i = -8; i <= 8; i++)
                {
                    float x = i * 0.98f + (row % 2) * 0.49f;
                    if (openMiddle && Mathf.Abs(x) < 1.25f) continue;
                    k.Solid(p, GalioShapes.Block, new Vector3(x, 0.3f + row * 0.62f, depth + (float)random.NextDouble() * 0.06f), new Vector3(0.95f, 0.59f, 0.4f), Color.Lerp(dark, wall, 0.25f + 0.5f * (float)random.NextDouble()));
                }
            }

            for (int side = -1; side <= 1; side += 2)
            {
                for (int c = 0; c < 2; c++)
                {
                    float x = side * (2.35f + c * 2.5f);
                    k.Solid(p, GalioShapes.Column, new Vector3(x, 1.5f, depth - 0.45f), new Vector3(0.62f, 3.1f, 0.62f), wall);
                    k.Solid(p, GalioShapes.Block, new Vector3(x, 0.12f, depth - 0.45f), new Vector3(0.86f, 0.26f, 0.8f), light);
                    k.Solid(p, GalioShapes.Block, new Vector3(x, 2.85f, depth - 0.45f), new Vector3(0.9f, 0.3f, 0.8f), light);
                }
            }
        }

        private static void Candles(StageKit s, Vector3 at, int count, int seed, float range = 0f)
        {
            var random = new System.Random(seed);
            for (int i = 0; i < count; i++)
            {
                float h = 0.16f + (float)random.NextDouble() * 0.26f;
                s.Candle(s.Still, at + new Vector3((i - (count - 1) * 0.5f) * 0.2f, 0f, ((float)random.NextDouble() - 0.5f) * 0.24f), h, 0.12f, true, i == 0 ? range : 0f, 1.2f);
            }
        }

        // ---------- The gate ----------

        /// <summary>
        /// Two ways out of a cleared floor: on the left the stair down, lit by
        /// what lies below, with eyes in it when a boss waits; on the right the
        /// way up into the evening, or the same way behind an iron gate.
        /// </summary>
        public static void Gate(SceneStage stage, BiomeId below, Color? eyes, bool shut)
        {
            var glow = GlowOf(below);
            var s = Room(stage, glow, 0.55f);
            if (s == null) return;
            var k = s.K;
            var p = s.Still;
            var wall = Palette.Hex(0x5E5678);
            var stone = Palette.Hex(0x857B9C);
            var dark = Color.Lerp(wall, Palette.Hex(0x140D20), 0.4f);
            s.Flags(p, new Vector3(0, 0, -0.4f), 15, 4, 1.05f, Palette.Hex(0x3F3752), Palette.Hex(0x5A5070), 7);
            var random = new System.Random(5);
            for (int row = 0; row < 7; row++)
            {
                for (int i = -8; i <= 8; i++)
                {
                    float x = i * 0.9f + (row % 2) * 0.45f, y = 0.28f + row * 0.55f;
                    if (y < 2.7f && Mathf.Abs(Mathf.Abs(x) - DoorX) < 1.5f) continue;
                    k.Solid(p, GalioShapes.Block, new Vector3(x, y, 2.62f + (float)random.NextDouble() * 0.05f), new Vector3(0.88f, 0.53f, 0.5f), Color.Lerp(dark, wall, 0.2f + 0.8f * (float)random.NextDouble()));
                }
            }

            // The two doorways, cut the same.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * DoorX;
                for (int post = -1; post <= 1; post += 2)
                {
                    for (int c = 0; c < 4; c++) k.Solid(p, GalioShapes.Block, new Vector3(x + post * 1.24f, 0.3f + c * 0.58f, 2.2f), new Vector3(0.5f + (c % 2) * 0.1f, 0.56f, 0.6f), Color.Lerp(stone, wall, (c & 1) * 0.5f));
                }

                k.Solid(p, GalioShapes.Block, new Vector3(x, 2.62f, 2.15f), new Vector3(3.1f, 0.46f, 0.7f), stone);
                k.Solid(p, GalioShapes.Block, new Vector3(x, 2.66f, 1.8f), new Vector3(0.46f, 0.6f, 0.2f), Color.Lerp(stone, Color.white, 0.2f));
                k.Solid(p, GalioShapes.Block, new Vector3(x, 0.03f, 1.8f), new Vector3(2.7f, 0.1f, 0.5f), Color.Lerp(stone, Color.white, 0.1f));
            }

            // Down: stair, ceiling and the lamps on the walls all sink away together, into the light of what is below.
            var down = Doorway(k, p, -1);
            var deep = Color.Lerp(Palette.Hex(0x100A1A), glow, 0.18f);
            for (int side = -1; side <= 1; side += 2) k.Box(down, new Vector3(side * 1.12f, 0.6f, 2.3f), new Vector3(0.2f, 4.6f, 4.6f), Color.Lerp(deep, wall, 0.25f));
            for (int i = 0; i < 8; i++)
            {
                float t = i / 7f, z = 0.35f + i * 0.55f;
                k.Solid(down, GalioShapes.Block, new Vector3(0f, -0.1f - i * 0.15f, z), new Vector3(2.06f, 0.3f, 0.6f), Color.Lerp(stone, glow, 0.1f + t * 0.5f), default, t * 0.3f);
                k.Solid(down, GalioShapes.Block, new Vector3(0f, 2.5f - i * 0.16f, z), new Vector3(2.06f, 0.36f, 0.6f), Color.Lerp(Color.Lerp(dark, wall, 0.4f), glow, t * 0.42f), default, t * 0.16f);
                if (i % 2 == 0) continue;
                for (int side = -1; side <= 1; side += 2)
                {
                    k.Prism(down, 6, new Vector3(side * 0.93f, 1.5f - i * 0.15f, z), new Vector3(0.14f, 0.26f, 0.14f), Color.Lerp(glow, Color.white, 0.45f), default, 0.95f);
                    k.Shine(down, MeshFactory.Quad, new Vector3(side * 0.88f, 1.5f - i * 0.15f, z - 0.1f), Vector3.one * 0.9f, glow.WithAlpha(0.4f));
                }
            }

            k.Box(down, new Vector3(0f, 0.2f, 4.7f), new Vector3(2.2f, 4f, 0.1f), Color.Lerp(deep, glow, 0.62f), default, 0.45f);
            k.Shine(down, MeshFactory.Quad, new Vector3(0f, 0f, 4.4f), new Vector3(3f, 2.4f, 1f), Color.Lerp(glow, Color.white, 0.25f).WithAlpha(0.55f));
            k.Pool(p, new Vector3(-DoorX, 0.03f, 0.9f), 3.6f, glow.WithAlpha(0.3f));
            k.Lamp(s.Live, new Vector3(-DoorX, 0.8f, 1.0f), glow, 4f, 1.3f);
            stage.Fx.Motes(s.Live, new Vector3(-DoorX, 0.8f, 2.4f), new Vector3(1.6f, 1.6f, 1f), Color.Lerp(glow, Color.white, 0.3f).WithAlpha(0.7f), 6f, 0.06f);
            if (eyes.HasValue) Waiting(s, Doorway(k, s.Live, -1), glow, eyes.Value);

            // Up: steps that climb into the evening.
            var dusk = Palette.Hex(0xFFC79A);
            var up = Doorway(k, p, 1);
            k.Box(up, new Vector3(0f, 1.2f, 4.9f), new Vector3(3.4f, 2.4f, 0.1f), Palette.Hex(0xFFB48C), default, 0.8f);
            k.Box(up, new Vector3(0f, 3.0f, 4.85f), new Vector3(3.4f, 1.5f, 0.1f), Palette.Hex(0xE88A96), default, 0.7f);
            k.Can(up, new Vector3(0.36f, 2.1f, 4.7f), new Vector3(0.7f, 0.03f, 0.7f), Palette.Hex(0xFFF3D8), new Vector3(90f, 0, 0), 1f);
            for (int i = 0; i < 8; i++) k.Solid(up, GalioShapes.Block, new Vector3(0f, 0.04f + i * 0.18f, 0.3f + i * 0.5f), new Vector3(2.06f, 0.22f, 0.56f), Color.Lerp(stone, dusk, 0.12f + i * 0.08f));
            for (int side = -1; side <= 1; side += 2) k.Box(up, new Vector3(side * 1.12f, 1.4f, 2.2f), new Vector3(0.2f, 3.4f, 4.4f), Color.Lerp(wall, dusk, 0.28f));
            if (!shut)
            {
                k.Shine(p, WorldMeshes.Shaft, new Vector3(DoorX - 0.1f, 0f, 1.7f), new Vector3(2f, 2.3f, 1f), dusk.WithAlpha(0.4f), new Vector3(0, 0, -8f));
                k.Pool(p, new Vector3(DoorX - 0.1f, 0.03f, 0.9f), 3.6f, dusk.WithAlpha(0.32f));
                k.Lamp(s.Live, new Vector3(DoorX, 1.2f, 0.9f), dusk, 3.6f, 1.2f);
                // The gate stands raised: only its spikes show under the lintel.
                Portcullis(k, p, new Vector3(DoorX, 3.62f, 2.4f), 2.0f);
            }
            else
            {
                Portcullis(k, p, new Vector3(DoorX, 1.42f, 2.2f), 2.0f);
                k.Solid(p, GalioShapes.Block, new Vector3(DoorX, 1.12f, 1.98f), new Vector3(0.52f, 0.52f, 0.2f), Palette.Hex(0xC8983E));
                k.Box(p, new Vector3(DoorX, 1.08f, 1.86f), new Vector3(0.09f, 0.22f, 0.04f), Palette.Hex(0x2A1A20));
                k.Solid(p, MeshFactory.Torus, new Vector3(DoorX, 1.42f, 2.0f), new Vector3(0.4f, 0.5f, 0.56f), StageKit.Iron, new Vector3(90f, 0, 0));
            }

            // Between the two: a brazier.
            k.Solid(p, GalioShapes.Block, new Vector3(0, 0.12f, 1.4f), new Vector3(0.66f, 0.24f, 0.6f), stone);
            k.Can(p, new Vector3(0, 0.6f, 1.4f), new Vector3(0.14f, 0.42f, 0.14f), StageKit.Iron);
            k.Cone(p, new Vector3(0, 1.08f, 1.4f), new Vector3(0.8f, 0.36f, 0.8f), StageKit.Iron, new Vector3(180f, 0, 0));
            s.Flame(new Vector3(0, 1.18f, 1.36f), 0.5f, 3.6f, 1.3f);
            s.Finish();
        }

        private const float DoorX = 2.15f;

        /// <summary>What lies behind a doorway, turned along the line of sight so the eye looks straight down it. Its floor starts at the sill.</summary>
        private static Transform Doorway(WorldKit k, Transform parent, int side) =>
            k.Pivot(parent, "Doorway", new Vector3(side * DoorX, 0f, 2.3f), new Vector3(0f, side * Mathf.Atan2(DoorX, 11.3f) * Mathf.Rad2Deg, 0f));

        /// <summary>Whoever guards the floor below: shoulders, horns, and two eyes that burn in their own colour.</summary>
        private static void Waiting(StageKit s, Transform down, Color glow, Color eyes)
        {
            var k = s.K;
            var shape = Color.Lerp(Palette.Hex(0x0C0714), glow, 0.06f);
            var boss = k.Pivot(down, "Waiting", new Vector3(0f, 0.1f, 2.4f));
            k.LiveSolid(boss, GalioShapes.Lump, new Vector3(0f, -0.1f, 0f), new Vector3(2.0f, 1.9f, 0.7f), shape);
            k.LiveSolid(boss, GalioShapes.Block, new Vector3(0f, 1.0f, -0.1f), new Vector3(0.74f, 0.66f, 0.6f), shape);
            for (int side = -1; side <= 1; side += 2)
            {
                k.LiveSolid(boss, GalioShapes.Block, new Vector3(side * 0.7f, 0.62f, -0.05f), new Vector3(0.56f, 0.4f, 0.6f), shape, new Vector3(0f, 0f, side * -16f));
                k.LiveSolid(boss, GalioShapes.Finial, new Vector3(side * 0.52f, 1.4f, -0.1f), new Vector3(0.22f, 0.7f, 0.22f), shape, new Vector3(0, 45f, side * -52f));
                k.LiveSolid(boss, GalioShapes.Finial, new Vector3(side * 0.74f, 1.66f, -0.1f), new Vector3(0.16f, 0.5f, 0.16f), shape, new Vector3(0, 45f, side * -8f));
                k.LiveSolid(boss, GalioShapes.Block, new Vector3(side * 0.18f, 1.04f, -0.46f), new Vector3(0.2f, 0.08f, 0.05f), eyes, new Vector3(0, 0, side * 14f), 1f);
                var burn = k.LiveShine(boss, MeshFactory.Quad, new Vector3(side * 0.2f, 1.04f, -0.6f), new Vector3(0.5f, 0.36f, 1f), eyes.WithAlpha(0.65f));
                s.Stage.Moves.Pulse(burn.GetComponent<Renderer>(), eyes.WithAlpha(0.65f), 0.3f, 1.3f, 0f);
            }

            s.Stage.Moves.Breathe(boss, 0.025f, 1.1f, 0f);
        }

        private static void Portcullis(WorldKit k, Transform p, Vector3 at, float width)
        {
            for (int i = 0; i < 6; i++)
            {
                float x = at.x + (i - 2.5f) * width / 6f;
                k.Box(p, new Vector3(x, at.y, at.z), new Vector3(0.1f, 2.5f, 0.1f), StageKit.Iron);
                k.Solid(p, GalioShapes.Finial, new Vector3(x, at.y - 1.34f, at.z), new Vector3(0.18f, 0.3f, 0.18f), Palette.Hex(0xA8A2BA), new Vector3(180f, 45f, 0));
            }

            for (int r = 0; r < 4; r++) k.Box(p, new Vector3(at.x, at.y - 0.95f + r * 0.62f, at.z - 0.02f), new Vector3(width, 0.1f, 0.12f), Palette.Hex(0x7E788E));
        }

        // ---------- The events ----------

        public static void Event(SceneStage stage, DenEventId id)
        {
            switch (id)
            {
                case DenEventId.ShutGate: ShutGate(stage); break;
                case DenEventId.CarvedHall: CarvedHall(stage); break;
                case DenEventId.OpenLedger: OpenLedger(stage); break;
                case DenEventId.LingeringShade: LingeringShade(stage); break;
                case DenEventId.RankDeeper: RankDeeper(stage); break;
                case DenEventId.BuckledPack: BuckledPack(stage); break;
                case DenEventId.QuenchingTrough: QuenchingTrough(stage); break;
                case DenEventId.HoodedTrader: HoodedTrader(stage); break;
                case DenEventId.WhisperingIdol: WhisperingIdol(stage); break;
                default: TitheBowl(stage); break;
            }

            Frame(stage);
        }

        /// <summary>The way up, closing: a slab of stone grinding down over the last of the evening.</summary>
        private static void ShutGate(SceneStage stage)
        {
            var dusk = Palette.Hex(0xFFC08A);
            var s = Room(stage, dusk, 0.42f);
            if (s == null) return;
            var k = s.K;
            var p = s.Still;
            var stone = Palette.Hex(0x7E7494);
            Hall(s, Palette.Hex(0x5C5476), 2.6f, true);
            k.Box(p, new Vector3(0, 1.5f, 5.4f), new Vector3(3.4f, 4f, 0.1f), Palette.Hex(0xF2A98A), default, 0.8f);
            for (int i = 0; i < 6; i++) k.Solid(p, GalioShapes.Block, new Vector3(0, 0.04f + i * 0.17f, 2.7f + i * 0.45f), new Vector3(2.2f, 0.2f, 0.5f), Color.Lerp(stone, dusk, 0.1f + i * 0.09f));
            for (int side = -1; side <= 1; side += 2)
            {
                for (int c = 0; c < 4; c++) k.Solid(p, GalioShapes.Block, new Vector3(side * 1.4f, 0.32f + c * 0.62f, 2.25f), new Vector3(0.56f, 0.6f, 0.7f), Color.Lerp(stone, Color.white, (c & 1) * 0.12f));
            }

            k.Solid(p, GalioShapes.Block, new Vector3(0, 2.72f, 2.2f), new Vector3(3.5f, 0.5f, 0.8f), Color.Lerp(stone, Color.white, 0.1f));
            // The slab, his face cut into it.
            var slab = k.Pivot(s.Live, "Slab", new Vector3(0, 1.72f, 2.3f));
            k.LiveSolid(slab, GalioShapes.Block, Vector3.zero, new Vector3(2.3f, 1.7f, 0.34f), Palette.Hex(0x6A5F86));
            for (int side = -1; side <= 1; side += 2) k.LiveSolid(slab, GalioShapes.Block, new Vector3(side * 0.42f, -0.1f, -0.19f), new Vector3(0.5f, 0.14f, 0.06f), Palette.GalioSigil, new Vector3(0, 0, side * 12f), 0.9f);
            for (int i = -2; i <= 2; i++) k.LiveSolid(slab, GalioShapes.Finial, new Vector3(i * 0.44f, -0.96f, 0f), new Vector3(0.36f, 0.34f, 0.3f), Palette.Hex(0xB8AECB), new Vector3(180f, 45f, 0));
            stage.Moves.Bob(slab, 0.025f, 13f, 0f);
            k.Shine(p, MeshFactory.Quad, new Vector3(0, 0.5f, 2.0f), new Vector3(3.2f, 1.3f, 1f), dusk.WithAlpha(0.38f));
            k.Pool(p, new Vector3(0, 0.03f, 0.7f), 5.4f, dusk.WithAlpha(0.42f));
            k.Lamp(s.Live, new Vector3(0, 0.6f, 1.2f), dusk, 4.6f, 1.6f);
            stage.Fx.Motes(s.Live, new Vector3(0, 1.3f, 1.8f), new Vector3(2.8f, 1.6f, 0.4f), new Color(0.9f, 0.8f, 0.72f, 0.8f), 22f, 0.06f);
            s.Mist(new Vector3(0, 0.25f, 1.5f), new Vector2(4.4f, 0.8f), new Color(0.85f, 0.7f, 0.66f, 0.2f));
            s.Finish();
        }

        /// <summary>Three statues, each with its number cut into the chest.</summary>
        private static void CarvedHall(SceneStage stage)
        {
            var gold = Palette.Hex(0xFFC45A);
            var s = Room(stage, gold, 0.55f);
            if (s == null) return;
            var k = s.K;
            var p = s.Still;
            Hall(s, Palette.Hex(0x57506E));
            var stone = Palette.Hex(0x9389A8);
            for (int n = 0; n < 3; n++)
            {
                var st = k.Pivot(p, "Statue", new Vector3((n - 1) * 1.55f, 0f, 0.9f - (n == 1 ? 0.25f : 0f)));
                k.Solid(st, GalioShapes.Block, new Vector3(0, 0.16f, 0), new Vector3(1.1f, 0.34f, 0.9f), Palette.Hex(0x6A6080));
                k.Solid(st, GalioShapes.Column, new Vector3(0, 0.85f, 0), new Vector3(0.86f, 1.1f, 0.62f), stone);
                k.Solid(st, GalioShapes.Block, new Vector3(0, 1.42f, 0), new Vector3(0.96f, 0.4f, 0.52f), stone);
                k.Solid(st, GalioShapes.Block, new Vector3(0, 1.86f, -0.03f), new Vector3(0.44f, 0.5f, 0.44f), Color.Lerp(stone, Color.white, 0.12f));
                k.Solid(st, GalioShapes.Block, new Vector3(0, 1.9f, -0.26f), new Vector3(0.32f, 0.08f, 0.06f), Palette.Hex(0x2A2140));
                if (n == 0)
                {
                    // A sword held up.
                    k.Box(st, new Vector3(0.58f, 1.5f, -0.2f), new Vector3(0.2f, 0.66f, 0.2f), stone, new Vector3(-20f, 0, -10f));
                    k.Box(st, new Vector3(0.62f, 2.15f, -0.34f), new Vector3(0.11f, 1.0f, 0.05f), Color.Lerp(stone, Color.white, 0.25f));
                    k.Box(st, new Vector3(0.62f, 1.72f, -0.34f), new Vector3(0.36f, 0.08f, 0.08f), stone);
                }
                else if (n == 1)
                {
                    // Both hands on a shield.
                    k.Can(st, new Vector3(0, 0.78f, -0.5f), new Vector3(0.86f, 0.06f, 0.86f), Color.Lerp(stone, Color.white, 0.2f), new Vector3(84f, 0, 0));
                    k.Ball(st, new Vector3(0, 0.78f, -0.58f), new Vector3(0.26f, 0.26f, 0.14f), stone);
                }
                else
                {
                    // One hand out: wait.
                    k.Box(st, new Vector3(-0.56f, 1.36f, -0.36f), new Vector3(0.2f, 0.2f, 0.7f), stone);
                    k.Box(st, new Vector3(-0.56f, 1.46f, -0.72f), new Vector3(0.26f, 0.34f, 0.08f), Color.Lerp(stone, Color.white, 0.2f));
                }

                // The number, in strokes of light.
                for (int bar = 0; bar <= n; bar++) k.Box(st, new Vector3((bar - n * 0.5f) * 0.15f, 1.42f, -0.29f), new Vector3(0.07f, 0.26f, 0.05f), gold, default, 1f);
                var halo = k.LiveShine(s.Live, MeshFactory.Quad, st.localPosition + new Vector3(0, 1.42f, -0.5f), new Vector3(1.4f, 1.0f, 1f), gold.WithAlpha(0.42f));
                stage.Moves.Pulse(halo.GetComponent<Renderer>(), gold.WithAlpha(0.42f), 0.4f, 1.6f, -n * 1.2f);
            }

            Candles(s, new Vector3(-3.4f, 0, 0.3f), 3, 4, 3.2f);
            Candles(s, new Vector3(3.4f, 0, 0.3f), 3, 9, 3.2f);
            s.Finish();
        }

        /// <summary>An open book on a stand, a wet pen over an empty line.</summary>
        private static void OpenLedger(SceneStage stage)
        {
            var violet = Palette.Hex(0xB884FF);
            var s = Room(stage, violet, 0.5f);
            if (s == null) return;
            var k = s.K;
            var p = s.Still;
            Hall(s, Palette.Hex(0x4E4570));
            // Shelves on both sides.
            Color[] spines = { Palette.Hex(0x9A4058), Palette.Hex(0x3F6A9A), Palette.Hex(0x4F8A6A), Palette.Hex(0xB08A44), Palette.Hex(0x7A54A8) };
            var random = new System.Random(12);
            for (int side = -1; side <= 1; side += 2)
            {
                float x0 = side * 3.55f;
                k.Box(p, new Vector3(x0, 1.4f, 1.9f), new Vector3(2.0f, 2.8f, 0.5f), StageKit.WoodDark);
                for (int r = 0; r < 4; r++)
                {
                    k.Box(p, new Vector3(x0, 0.28f + r * 0.66f, 1.62f), new Vector3(1.96f, 0.08f, 0.3f), StageKit.Wood);
                    float x = -0.88f;
                    while (x < 0.84f)
                    {
                        float w = 0.08f + (float)random.NextDouble() * 0.09f;
                        float h = 0.36f + (float)random.NextDouble() * 0.16f;
                        k.Box(p, new Vector3(x0 + x + w * 0.5f, 0.32f + r * 0.66f + h * 0.5f, 1.62f), new Vector3(w * 0.9f, h, 0.24f), spines[random.Next(5)], new Vector3(0, 0, random.Next(6) == 0 ? 8f : 0f));
                        x += w;
                    }
                }
            }

            // The stand.
            k.Can(p, new Vector3(0, 0.06f, 0.3f), new Vector3(1.0f, 0.06f, 1.0f), StageKit.Wood);
            k.Can(p, new Vector3(0, 0.5f, 0.3f), new Vector3(0.2f, 0.46f, 0.2f), StageKit.WoodDark);
            k.Box(p, new Vector3(0, 1.02f, 0.26f), new Vector3(1.9f, 0.1f, 1.0f), StageKit.Wood, new Vector3(-34f, 0, 0));
            var book = k.Pivot(p, "Book", new Vector3(0, 1.12f, 0.2f), new Vector3(-34f, 0, 0));
            k.Box(book, new Vector3(0, 0, 0), new Vector3(1.86f, 0.06f, 1.06f), Palette.Hex(0x7E2F48));
            for (int side = -1; side <= 1; side += 2)
            {
                k.Box(book, new Vector3(side * 0.44f, 0.07f, 0), new Vector3(0.88f, 0.09f, 0.98f), Palette.Hex(0xF4E6C6), new Vector3(0, 0, side * 5f), 0.18f);
                for (int line = 0; line < 6; line++)
                {
                    bool blank = side > 0 && line == 2;
                    float w = blank ? 0.66f : 0.4f + 0.26f * (float)random.NextDouble();
                    k.Box(book, new Vector3(side * 0.44f - (0.66f - w) * 0.5f, 0.125f + (side * side) * 0.0f, 0.36f - line * 0.145f), new Vector3(w, 0.012f, blank ? 0.02f : 0.05f), blank ? Palette.Hex(0xE04A5A) : Palette.Hex(0x4A3850), new Vector3(0, 0, side * 5f), blank ? 0.7f : 0f);
                }
            }

            // The pen stands over the empty line by itself.
            var pen = k.Pivot(s.Live, "Pen", new Vector3(0.56f, 1.52f, -0.12f), new Vector3(10f, 0, -28f));
            k.LiveSolid(pen, GalioShapes.Finial, new Vector3(0, -0.2f, 0), new Vector3(0.06f, 0.2f, 0.06f), Palette.Hex(0x3A2A44), new Vector3(180f, 0, 0));
            k.LiveSolid(pen, MeshFactory.Primitive(PrimitiveType.Sphere), new Vector3(0.02f, 0.26f, 0), new Vector3(0.2f, 0.78f, 0.04f), Palette.Hex(0xF3F0FF), new Vector3(0, 0, -4f), 0.25f);
            stage.Moves.Hover(pen, 0.05f, 1.5f, 0f, 8f);
            k.Shine(p, MeshFactory.Quad, new Vector3(0, 1.4f, -0.4f), new Vector3(3.6f, 2.2f, 1f), violet.WithAlpha(0.34f));
            k.Lamp(s.Live, new Vector3(0, 2.2f, -0.6f), Color.Lerp(violet, Color.white, 0.4f), 4f, 1.1f);
            k.Ball(p, new Vector3(1.25f, 0.1f, 0.1f), new Vector3(0.26f, 0.22f, 0.26f), Palette.Hex(0x2C2340));
            Candles(s, new Vector3(-1.6f, 0, 0.4f), 3, 6, 3f);
            Candles(s, new Vector3(1.75f, 0, 0.6f), 2, 8);
            stage.Fx.Motes(s.Live, new Vector3(0, 1.6f, 0), new Vector3(3f, 1.8f, 1f), Color.Lerp(violet, Color.white, 0.4f).WithAlpha(0.8f), 9f, 0.05f);
            s.Finish();
        }

        /// <summary>A cloak with nobody in it, between two old graves, looking your way.</summary>
        private static void LingeringShade(SceneStage stage)
        {
            var pale = Palette.Hex(0x9AB4FF);
            var s = Room(stage, pale, 0.45f);
            if (s == null) return;
            var k = s.K;
            var p = s.Still;
            Hall(s, Palette.Hex(0x4A4A72));
            k.Shine(p, WorldMeshes.Shaft, new Vector3(0.1f, 0f, 1.4f), new Vector3(2.6f, 3.4f, 1f), pale.WithAlpha(0.42f), new Vector3(0, 0, -6f));
            var shade = k.Pivot(s.Live, "Shade", new Vector3(0, 0.18f, 0.6f), new Vector3(0, 8f, 0));
            var cloak = Palette.Hex(0x3A3C78);
            var fold = Palette.Hex(0x565CA8);
            k.LiveSolid(shade, MeshFactory.Cone, new Vector3(0, 0.75f, 0), new Vector3(1.15f, 1.6f, 0.9f), cloak, default, 0.2f);
            k.LiveSolid(shade, GalioShapes.Lump, new Vector3(0, 1.22f, 0), new Vector3(0.86f, 0.62f, 0.66f), fold, default, 0.2f);
            k.LiveSolid(shade, MeshFactory.Primitive(PrimitiveType.Sphere), new Vector3(0, 1.68f, 0), new Vector3(0.62f, 0.7f, 0.62f), fold, default, 0.2f);
            k.LiveSolid(shade, MeshFactory.Primitive(PrimitiveType.Sphere), new Vector3(0, 1.64f, -0.16f), new Vector3(0.44f, 0.52f, 0.4f), Palette.Hex(0x0E0B1E));
            for (int side = -1; side <= 1; side += 2)
            {
                k.LiveSolid(shade, MeshFactory.Primitive(PrimitiveType.Sphere), new Vector3(side * 0.1f, 1.68f, -0.35f), new Vector3(0.09f, 0.06f, 0.05f), Palette.Hex(0xE8F2FF), new Vector3(0, 0, side * 12f), 1f);
                var arm = k.LiveSolid(shade, MeshFactory.Cone, new Vector3(side * 0.52f, 1.0f, -0.18f), new Vector3(0.34f, 0.8f, 0.3f), fold, new Vector3(30f, 0, side * 34f), 0.2f);
                stage.Moves.Sway(arm, Vector3.forward, 6f, 0.9f, side);
                k.LiveShine(shade, MeshFactory.Quad, new Vector3(side * 0.1f, 1.68f, -0.5f), new Vector3(0.5f, 0.34f, 1f), pale.WithAlpha(0.7f));
            }

            var aura = k.LiveShine(shade, MeshFactory.Quad, new Vector3(0, 1.1f, 0.5f), new Vector3(3.4f, 3.4f, 1f), pale.WithAlpha(0.42f));
            stage.Moves.Pulse(aura.GetComponent<Renderer>(), pale.WithAlpha(0.42f), 0.3f, 1.1f, 0f);
            stage.Moves.Hover(shade, 0.09f, 1.1f, 0f, 5f);
            k.Lamp(s.Live, new Vector3(0, 1.4f, -0.9f), pale, 4f, 1.3f);
            for (int side = -1; side <= 1; side += 2)
            {
                k.Solid(p, WorldMeshes.Coffin, new Vector3(side * 2.5f, 0.3f, 0.6f), new Vector3(1.1f, 0.55f, 1.7f), Palette.Hex(0x5A5478), new Vector3(0, side * 24f, 0));
                Candles(s, new Vector3(side * 1.55f, 0, 0.3f), 2, 3 + side, 0f);
            }

            s.Mist(new Vector3(0, 0.2f, 0.3f), new Vector2(5f, 0.9f), pale.WithAlpha(0.24f));
            stage.Fx.Motes(s.Live, new Vector3(0, 1.2f, 0.4f), new Vector3(2.6f, 2f, 1f), pale.WithAlpha(0.7f), 9f, 0.06f);
            s.Finish();
        }

        /// <summary>A stair that went further than it said: claw marks, bones, and eyes in the dark.</summary>
        private static void RankDeeper(SceneStage stage)
        {
            var red = Palette.Hex(0xFF4A44);
            var s = Room(stage, red, 0.36f);
            if (s == null) return;
            var k = s.K;
            var p = s.Still;
            Hall(s, Palette.Hex(0x53405E), 2.6f, true);
            var stone = Palette.Hex(0x74607E);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int c = 0; c < 4; c++) k.Solid(p, GalioShapes.Block, new Vector3(side * 1.42f, 0.32f + c * 0.62f, 2.25f), new Vector3(0.56f, 0.6f, 0.7f), Color.Lerp(stone, Color.black, (c & 1) * 0.12f));
                for (int claw = 0; claw < 4; claw++) k.Box(p, new Vector3(side * 3.6f + claw * 0.17f, 1.5f - claw * 0.05f, 2.36f), new Vector3(0.06f, 0.95f, 0.05f), Palette.Hex(0x1A0F20), new Vector3(0, 0, -22f));
            }

            k.Solid(p, GalioShapes.Block, new Vector3(0, 2.72f, 2.2f), new Vector3(3.5f, 0.5f, 0.8f), stone);
            k.Box(p, new Vector3(0, 1.2f, 5.6f), new Vector3(3.6f, 4.4f, 0.1f), Palette.Hex(0x24101C));
            for (int i = 0; i < 6; i++) k.Solid(p, GalioShapes.Block, new Vector3(0, -0.04f - i * 0.2f, 2.4f + i * 0.45f), new Vector3(2.2f, 0.24f, 0.5f), Color.Lerp(stone, red, 0.08f + i * 0.09f));
            k.Shine(p, MeshFactory.Quad, new Vector3(0, 0.3f, 2.3f), new Vector3(3.6f, 2.2f, 1f), red.WithAlpha(0.36f));
            k.Pool(p, new Vector3(0, 0.03f, 0.8f), 5f, red.WithAlpha(0.3f));
            k.Lamp(s.Live, new Vector3(0, 0.5f, 1.4f), red, 4.2f, 1.4f);
            Vector3[] eyes = { new Vector3(0f, 1.35f, 4.4f), new Vector3(-0.72f, 0.85f, 4.0f), new Vector3(0.7f, 0.72f, 3.8f), new Vector3(0.52f, 1.75f, 4.8f), new Vector3(-0.5f, 1.85f, 4.9f) };
            for (int i = 0; i < eyes.Length; i++)
            {
                float size = i == 0 ? 1.5f : 0.8f;
                for (int side = -1; side <= 1; side += 2)
                {
                    k.Box(p, eyes[i] + new Vector3(side * 0.13f * size, 0, 0), new Vector3(0.14f, 0.055f, 0.03f) * size, Palette.Hex(0xFFB060), new Vector3(0, 0, side * 16f), 1f);
                    var burn = k.LiveShine(s.Live, MeshFactory.Quad, eyes[i] + new Vector3(side * 0.13f * size, 0, -0.1f), new Vector3(0.6f, 0.4f, 1f) * size, red.WithAlpha(0.75f));
                    stage.Moves.Pulse(burn.GetComponent<Renderer>(), red.WithAlpha(0.75f), 0.5f, 0.9f + i * 0.23f, i * 1.7f);
                }
            }

            // Those who came this far.
            for (int i = 0; i < 6; i++)
            {
                float x = (i < 3 ? -1f : 1f) * (1.75f + (i % 3) * 0.42f);
                var skull = k.Pivot(p, "Skull", new Vector3(x, 0.17f + (i % 3 == 1 ? 0.02f : 0f), 0.55f + (i % 2) * 0.4f), new Vector3(0, i * 37f - 70f, (i % 3) * 14f - 12f));
                k.Ball(skull, new Vector3(0, 0.08f, 0), new Vector3(0.36f, 0.34f, 0.4f), Palette.Hex(0xD8CCB6));
                k.Box(skull, new Vector3(0, -0.08f, -0.08f), new Vector3(0.22f, 0.14f, 0.24f), Palette.Hex(0xC4B69E));
                for (int side = -1; side <= 1; side += 2) k.Ball(skull, new Vector3(side * 0.085f, 0.07f, -0.17f), new Vector3(0.1f, 0.11f, 0.08f), Palette.Hex(0x20141E));
            }

            s.Mist(new Vector3(0, 0.2f, 1.2f), new Vector2(5f, 0.8f), new Color(0.7f, 0.25f, 0.3f, 0.24f));
            stage.Fx.Embers(s.Live, new Vector3(0, 0.3f, 2.2f), new Vector3(2f, 0.3f, 0.8f), red, 5f);
            s.Finish();
        }

        /// <summary>A pack against the wall, still buckled, and what lay beside it.</summary>
        private static void BuckledPack(SceneStage stage)
        {
            var torch = Palette.Torch;
            var s = Room(stage, torch, 0.5f);
            if (s == null) return;
            var k = s.K;
            var p = s.Still;
            Hall(s, Palette.Hex(0x585078), 1.9f);
            var hide = Palette.Hex(0x9A6242);
            var dark = Palette.Hex(0x6A4030);
            var pack = k.Pivot(p, "Pack", new Vector3(0, 0, 0.6f), new Vector3(-6f, 14f, 0));
            k.Solid(pack, GalioShapes.Worn, new Vector3(0, 0.72f, 0), new Vector3(1.4f, 1.4f, 0.8f), hide);
            k.Solid(pack, GalioShapes.Worn, new Vector3(0, 1.2f, -0.1f), new Vector3(1.5f, 0.62f, 0.86f), dark);
            for (int side = -1; side <= 1; side += 2)
            {
                k.Box(pack, new Vector3(side * 0.36f, 0.78f, -0.44f), new Vector3(0.15f, 1.0f, 0.08f), Palette.Hex(0x4C2C24));
                k.Box(pack, new Vector3(side * 0.36f, 0.74f, -0.5f), new Vector3(0.27f, 0.25f, 0.05f), Palette.Hex(0xF0BE52), default, 0.25f);
                k.Box(pack, new Vector3(side * 0.36f, 0.74f, -0.53f), new Vector3(0.14f, 0.12f, 0.05f), Palette.Hex(0x4C2C24));
                k.Solid(pack, GalioShapes.Worn, new Vector3(side * 0.84f, 0.5f, -0.02f), new Vector3(0.34f, 0.66f, 0.56f), dark);
            }

            // The bedroll on top, a rope, a flask.
            k.Can(pack, new Vector3(0, 1.66f, 0), new Vector3(0.44f, 0.76f, 0.44f), Palette.Hex(0x5E7FA8), new Vector3(0, 0, 90f));
            for (int side = -1; side <= 1; side += 2)
            {
                k.Can(pack, new Vector3(side * 0.77f, 1.66f, 0), new Vector3(0.3f, 0.02f, 0.3f), Palette.Hex(0x8FB0D0), new Vector3(0, 0, 90f));
                k.Can(pack, new Vector3(side * 0.4f, 1.66f, 0), new Vector3(0.47f, 0.05f, 0.47f), Palette.Hex(0x4C2C24), new Vector3(0, 0, 90f));
            }

            k.Ball(p, new Vector3(-1.32f, 0.22f, 0.1f), new Vector3(0.42f, 0.44f, 0.42f), Palette.Hex(0xE8506A), default, 0.5f);
            k.Can(p, new Vector3(-1.32f, 0.5f, 0.1f), new Vector3(0.14f, 0.1f, 0.14f), Palette.Hex(0xE8DCC2));
            k.Shine(p, MeshFactory.Quad, new Vector3(-1.32f, 0.26f, -0.2f), Vector3.one * 1.2f, Palette.Hex(0xE8506A).WithAlpha(0.42f));
            // One boot standing, one lying; the lantern still burns.
            var boots = Palette.Hex(0x7A4A36);
            k.Box(p, new Vector3(1.35f, 0.3f, 0.3f), new Vector3(0.28f, 0.6f, 0.3f), boots);
            k.Box(p, new Vector3(1.35f, 0.1f, 0.12f), new Vector3(0.28f, 0.2f, 0.6f), boots);
            k.Box(p, new Vector3(1.86f, 0.15f, -0.05f), new Vector3(0.6f, 0.28f, 0.3f), boots, new Vector3(0, 18f, 0));
            k.Box(p, new Vector3(2.14f, 0.24f, -0.12f), new Vector3(0.2f, 0.52f, 0.28f), boots, new Vector3(0, 18f, 0));
            s.Lantern(p, new Vector3(-2.3f, 0, 0.35f), 0.72f, Palette.Hex(0xFFB65A), 5.5f, 1.9f);
            k.Pool(p, new Vector3(-1.6f, 0.03f, 0.1f), 5f, torch.WithAlpha(0.28f));
            for (int i = 0; i < 5; i++) s.Coin(p, new Vector3(0.75f + i * 0.17f, 0.03f + (i % 2) * 0.02f, -0.42f - (i % 3) * 0.12f), 0.2f, new Vector3(i * 7f, i * 40f, 6f));
            stage.Fx.Motes(s.Live, new Vector3(0, 1.2f, 0), new Vector3(5f, 2f, 1f), torch.WithAlpha(0.5f), 6f, 0.05f);
            s.Finish();
        }

        /// <summary>Black water under the anvils, a blade still in it.</summary>
        private static void QuenchingTrough(SceneStage stage)
        {
            var ember = Palette.Hex(0xFF8038);
            var s = Room(stage, ember, 0.42f);
            if (s == null) return;
            var k = s.K;
            var p = s.Still;
            Hall(s, Palette.Hex(0x5E4658));
            var stone = Palette.Hex(0x82687A);
            // Coals along the wall.
            k.Box(p, new Vector3(0, 0.42f, 2.0f), new Vector3(4.2f, 0.7f, 0.5f), Palette.Hex(0x4A3038));
            for (int i = 0; i < 15; i++) k.Rock(p, i % 6, new Vector3(-1.95f + i * 0.28f, 0.82f, 1.95f), Vector3.one * 0.3f, i % 3 == 0 ? Palette.Hex(0x4A2430) : ember, new Vector3(i * 40f, i * 70f, 0));
            k.Shine(p, MeshFactory.Quad, new Vector3(0, 1.0f, 1.7f), new Vector3(5.4f, 1.9f, 1f), ember.WithAlpha(0.6f));
            k.Lamp(s.Live, new Vector3(0, 1.2f, 1.2f), ember, 5f, 1.8f);
            // The trough.
            k.Solid(p, GalioShapes.Block, new Vector3(0, 0.42f, 0.35f), new Vector3(2.7f, 0.78f, 1.05f), stone);
            k.Solid(p, GalioShapes.Block, new Vector3(0, 0.82f, 0.35f), new Vector3(2.9f, 0.16f, 1.2f), Color.Lerp(stone, Color.white, 0.12f));
            k.Box(p, new Vector3(0, 0.905f, 0.35f), new Vector3(2.5f, 0.03f, 0.86f), Palette.Hex(0x1A1626));
            for (int i = 0; i < 5; i++) k.Box(p, new Vector3(-0.95f + i * 0.48f, 0.925f, 0.2f + (i % 2) * 0.26f), new Vector3(0.36f, 0.012f, 0.035f), ember, new Vector3(0, 10f - i * 6f, 0), 0.8f);
            for (int side = -1; side <= 1; side += 2) k.Solid(p, GalioShapes.Block, new Vector3(side * 0.95f, 0.1f, 0.35f), new Vector3(0.36f, 0.24f, 1.16f), Palette.Hex(0x5A4454));
            // The blade, red where it is still out of the water.
            var sword = k.Pivot(p, "Blade", new Vector3(0.34f, 0.92f, 0.3f), new Vector3(0, 0, -22f));
            k.Box(sword, new Vector3(0, 0.32f, 0), new Vector3(0.17f, 0.64f, 0.05f), Palette.Hex(0xFF6A30), default, 0.9f);
            k.Box(sword, new Vector3(0, 0.76f, 0), new Vector3(0.17f, 0.36f, 0.05f), Palette.Hex(0xE0C8C4), default, 0.25f);
            k.Box(sword, new Vector3(0, 0.97f, 0), new Vector3(0.56f, 0.1f, 0.12f), Palette.Hex(0xE0A844));
            k.Can(sword, new Vector3(0, 1.17f, 0), new Vector3(0.1f, 0.17f, 0.1f), StageKit.WoodDark);
            k.Ball(sword, new Vector3(0, 1.38f, 0), Vector3.one * 0.16f, Palette.Hex(0xE0A844));
            k.Shine(p, MeshFactory.Quad, new Vector3(0.45f, 1.2f, 0f), Vector3.one * 1.6f, ember.WithAlpha(0.46f));
            stage.Fx.Smoke(s.Live, new Vector3(0.3f, 0.98f, 0.35f), new Color(0.86f, 0.8f, 0.88f, 0.5f), 0.3f, 9f, 0.42f);
            // An anvil either side.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 2.35f;
                k.Can(p, new Vector3(x, 0.25f, 0.4f), new Vector3(0.7f, 0.25f, 0.7f), StageKit.Wood);
                k.Box(p, new Vector3(x, 0.6f, 0.4f), new Vector3(0.36f, 0.22f, 0.3f), StageKit.Iron);
                k.Box(p, new Vector3(x, 0.8f, 0.4f), new Vector3(1.0f, 0.2f, 0.42f), Palette.Hex(0x8E889E));
                k.Cone(p, new Vector3(x + side * 0.64f, 0.8f, 0.4f), new Vector3(0.22f, 0.4f, 0.32f), Palette.Hex(0x8E889E), new Vector3(0, 0, side * -90f));
            }

            k.Box(p, new Vector3(-2.35f, 0.98f, 0.36f), new Vector3(0.36f, 0.18f, 0.2f), StageKit.Iron, new Vector3(0, 25f, 0));
            k.Can(p, new Vector3(-2.05f, 0.98f, 0.2f), new Vector3(0.08f, 0.38f, 0.08f), StageKit.WoodLight, new Vector3(0, 25f, 90f));
            stage.Fx.Embers(s.Live, new Vector3(0, 0.9f, 1.8f), new Vector3(3.8f, 0.2f, 0.4f), ember, 7f);
            s.Finish();
        }

        /// <summary>A hooded thing behind a tray of bottles, the prices chalked on the floor.</summary>
        private static void HoodedTrader(SceneStage stage)
        {
            var green = Palette.Hex(0x8FE07A);
            var s = Room(stage, Palette.Torch, 0.5f);
            if (s == null) return;
            var k = s.K;
            var p = s.Still;
            Hall(s, Palette.Hex(0x4E4A6E));
            var cloth = Palette.Hex(0x4F6148);
            var fold = Palette.Hex(0x6E8260);
            var body = k.Pivot(s.Live, "Trader", new Vector3(0, 0, 1.05f));
            k.LiveSolid(body, GalioShapes.Lump, new Vector3(0, 0.5f, 0), new Vector3(1.9f, 1.3f, 1.2f), cloth);
            k.LiveSolid(body, GalioShapes.Lump, new Vector3(0, 1.0f, -0.06f), new Vector3(1.3f, 0.86f, 0.96f), fold);
            var head = k.Pivot(body, "Head", new Vector3(0, 1.46f, -0.2f), new Vector3(14f, 0, 0));
            k.LiveSolid(head, MeshFactory.Primitive(PrimitiveType.Sphere), Vector3.zero, new Vector3(0.84f, 0.84f, 0.8f), cloth);
            k.LiveSolid(head, MeshFactory.Cone, new Vector3(0, 0.38f, 0.16f), new Vector3(0.6f, 0.6f, 0.6f), cloth, new Vector3(34f, 0, 0));
            k.LiveSolid(head, MeshFactory.Primitive(PrimitiveType.Sphere), new Vector3(0, -0.05f, -0.2f), new Vector3(0.6f, 0.62f, 0.5f), Palette.Hex(0x120D18));
            // Teeth, and nothing else.
            for (int i = 0; i < 6; i++) k.LiveSolid(head, GalioShapes.Finial, new Vector3((i - 2.5f) * 0.075f, -0.17f + Mathf.Abs(i - 2.5f) * 0.018f, -0.44f), new Vector3(0.055f, 0.1f, 0.04f), Palette.Hex(0xF2EAD0), new Vector3(180f, 0, 0), 0.4f);
            for (int side = -1; side <= 1; side += 2) k.LiveSolid(head, MeshFactory.Primitive(PrimitiveType.Sphere), new Vector3(side * 0.13f, 0.06f, -0.43f), new Vector3(0.08f, 0.045f, 0.03f), Palette.Hex(0xFFE07A), new Vector3(0, 0, side * -14f), 1f);
            stage.Moves.Sway(head, Vector3.up, 9f, 0.7f, 0f);
            stage.Moves.Breathe(body, 0.02f, 1.3f, 0f);
            // The tray.
            k.Box(p, new Vector3(0, 0.36f, 0.05f), new Vector3(2.3f, 0.1f, 0.72f), StageKit.Wood);
            for (int side = -1; side <= 1; side += 2)
            {
                k.Box(p, new Vector3(side * 1.0f, 0.17f, 0.05f), new Vector3(0.12f, 0.34f, 0.6f), StageKit.WoodDark);
                k.Box(p, new Vector3(0, 0.44f, 0.05f + side * 0.35f), new Vector3(2.3f, 0.1f, 0.05f), StageKit.WoodLight);
            }

            Color[] glass = { Palette.Hex(0xE8506A), Palette.Hex(0xA66BFF), Palette.Hex(0xE8506A), green, Palette.Hex(0xE8506A), Palette.Hex(0xA66BFF) };
            for (int i = 0; i < glass.Length; i++)
            {
                var at = new Vector3(-0.88f + i * 0.35f, 0.58f, (i % 2) * 0.16f - 0.02f);
                k.Ball(p, at, new Vector3(0.27f, 0.3f, 0.27f), glass[i], default, 0.6f);
                k.Can(p, at + Vector3.up * 0.2f, new Vector3(0.1f, 0.08f, 0.1f), Palette.Hex(0xE8DCC2));
                k.Shine(p, MeshFactory.Quad, at + new Vector3(0, 0, -0.25f), Vector3.one * 0.75f, glass[i].WithAlpha(0.42f));
            }

            // Chalk: strokes and crosses.
            for (int i = 0; i < 9; i++) k.Box(p, new Vector3(-1.1f + (i % 5) * 0.12f + (i / 5) * 1.5f, 0.02f, -0.62f), new Vector3(0.035f, 0.012f, 0.26f), Palette.Hex(0xE4E0EC), new Vector3(0, i % 5 == 4 ? 60f : (i * 13) % 9, 0), 0.2f);
            s.Lantern(p, new Vector3(1.9f, 0, 0.5f), 0.7f, Palette.Hex(0xFFB65A), 4.6f, 1.6f);
            Candles(s, new Vector3(-1.9f, 0, 0.5f), 3, 14, 3f);
            k.Pool(p, new Vector3(0.6f, 0.03f, -0.2f), 5f, Palette.Torch.WithAlpha(0.24f));
            s.Finish();
        }

        /// <summary>A stone face with a lit mouth, and what others left in front of it.</summary>
        private static void WhisperingIdol(SceneStage stage)
        {
            var green = Palette.Hex(0x6BE8B4);
            var s = Room(stage, green, 0.46f);
            if (s == null) return;
            var k = s.K;
            var p = s.Still;
            Hall(s, Palette.Hex(0x48506A));
            var stone = Palette.Hex(0x7C8494);
            var light = Palette.Hex(0xA2ACB6);
            for (int i = 0; i < 3; i++) k.Solid(p, GalioShapes.Block, new Vector3(0, 0.1f + i * 0.2f, 0.9f + i * 0.12f), new Vector3(2.9f - i * 0.5f, 0.22f, 1.3f - i * 0.2f), Color.Lerp(stone, light, i * 0.25f));
            var idol = k.Pivot(p, "Idol", new Vector3(0, 0.6f, 1.05f));
            k.Solid(idol, GalioShapes.Worn, new Vector3(0, 0.85f, 0), new Vector3(1.5f, 1.8f, 0.9f), stone);
            k.Solid(idol, GalioShapes.Block, new Vector3(0, 1.3f, -0.4f), new Vector3(1.4f, 0.24f, 0.3f), light);
            k.Solid(idol, GalioShapes.Finial, new Vector3(0, 1.0f, -0.52f), new Vector3(0.34f, 0.6f, 0.3f), light, new Vector3(0, 45f, 0));
            for (int side = -1; side <= 1; side += 2)
            {
                k.Box(idol, new Vector3(side * 0.38f, 1.08f, -0.45f), new Vector3(0.36f, 0.1f, 0.08f), green, new Vector3(0, 0, side * -8f), 1f);
                k.Solid(idol, GalioShapes.Horn, new Vector3(side * 0.78f, 1.5f, 0), new Vector3(0.36f, 0.8f, 0.36f), light, new Vector3(0, 0, side * -34f));
                k.Solid(idol, GalioShapes.Block, new Vector3(side * 0.78f, 0.82f, -0.06f), new Vector3(0.22f, 0.7f, 0.5f), light);
            }

            k.Box(idol, new Vector3(0, 0.5f, -0.44f), new Vector3(0.8f, 0.46f, 0.1f), Palette.Hex(0x0E1A1C));
            k.Box(idol, new Vector3(0, 0.42f, -0.46f), new Vector3(0.62f, 0.24f, 0.1f), green, default, 0.9f);
            for (int i = 0; i < 4; i++) k.Solid(idol, GalioShapes.Finial, new Vector3((i - 1.5f) * 0.2f, 0.66f, -0.5f), new Vector3(0.16f, 0.18f, 0.12f), light, new Vector3(180f, 45f, 0));
            var breath = k.LiveShine(s.Live, MeshFactory.Quad, new Vector3(0, 1.1f, 0.3f), new Vector3(3.2f, 2.0f, 1f), green.WithAlpha(0.5f));
            stage.Moves.Pulse(breath.GetComponent<Renderer>(), green.WithAlpha(0.5f), 0.45f, 1.6f, 0f);
            k.Lamp(s.Live, new Vector3(0, 1.0f, -0.4f), green, 4f, 1.5f);
            stage.Fx.Motes(s.Live, new Vector3(0, 1.1f, -0.1f), new Vector3(1.6f, 0.9f, 0.8f), green.WithAlpha(0.9f), 14f, 0.07f);
            // Whispers: rings of light leaving the mouth.
            for (int i = 0; i < 3; i++)
            {
                var ring = k.LiveShine(s.Live, WorldMeshes.Annulus(0.9f), new Vector3((i - 1) * 0.9f, 1.55f + i * 0.2f, 0.1f), new Vector3(0.7f + i * 0.16f, 1f, 0.7f + i * 0.16f), green.WithAlpha(0.32f), new Vector3(90f, 0, 0));
                stage.Moves.Hover(ring, 0.12f, 0.8f + i * 0.2f, i * 2f, 0f);
            }

            s.Coins(p, new Vector3(-1.15f, 0.02f, 0.05f), 0.34f, 10, 0.18f, 2);
            Candles(s, new Vector3(-2.0f, 0, 0.6f), 3, 5, 3f);
            Candles(s, new Vector3(2.0f, 0, 0.6f), 3, 7, 3f);
            k.Ball(p, new Vector3(1.05f, 0.16f, 0.05f), new Vector3(0.34f, 0.32f, 0.34f), Palette.Hex(0xD8485E));
            k.Ball(p, new Vector3(1.36f, 0.14f, 0.16f), new Vector3(0.3f, 0.28f, 0.3f), Palette.Hex(0xE8A04A));
            s.Finish();
        }

        /// <summary>A bronze bowl of other people's gold over a slow fire.</summary>
        private static void TitheBowl(SceneStage stage)
        {
            var gold = Palette.Hex(0xFFC04A);
            var s = Room(stage, gold, 0.5f);
            if (s == null) return;
            var k = s.K;
            var p = s.Still;
            Hall(s, Palette.Hex(0x54486C));
            var bronze = Palette.Hex(0xB87A3E);
            for (int i = 0; i < 2; i++) k.Prism(p, 12, new Vector3(0, 0.1f + i * 0.2f, 0.6f), new Vector3(3.0f - i * 0.6f, 0.2f, 2.2f - i * 0.44f), Color.Lerp(Palette.Hex(0x6A6084), Color.white, i * 0.1f));
            for (int i = 0; i < 3; i++)
            {
                float a = (i * 120f + 30f) * Mathf.Deg2Rad;
                k.Solid(p, GalioShapes.Horn, new Vector3(Mathf.Cos(a) * 0.62f, 0.72f, 0.6f + Mathf.Sin(a) * 0.5f), new Vector3(0.26f, 0.8f, 0.26f), Palette.Hex(0x8A5630), new Vector3(0, 0, -Mathf.Cos(a) * 18f));
            }

            k.Solid(p, BowlMesh, new Vector3(0, 0.92f, 0.6f), new Vector3(1.0f, 1.0f, 0.86f), bronze);
            k.Solid(p, MeshFactory.Torus, new Vector3(0, 1.42f, 0.6f), new Vector3(2.12f, 0.8f, 1.82f), Palette.Hex(0xE8A85A), default, 0.12f);
            for (int side = -1; side <= 1; side += 2) k.Solid(p, MeshFactory.Torus, new Vector3(side * 1.1f, 1.18f, 0.5f), new Vector3(0.36f, 0.8f, 0.36f), Palette.Hex(0xE8A85A), new Vector3(90f, 0, 0));
            // His mark on the belly.
            for (int side = -1; side <= 1; side += 2) k.Box(p, new Vector3(side * 0.24f, 1.16f, -0.16f), new Vector3(0.3f, 0.07f, 0.06f), Palette.GalioSigil, new Vector3(18f, 0, side * 12f), 0.9f);
            s.Coins(p, new Vector3(0, 1.36f, 0.6f), 0.82f, 40, 0.24f, 6);
            for (int i = 0; i < 12; i++) s.Coin(p, new Vector3(-1.5f + i * 0.27f, 0.23f - (Mathf.Abs(i - 5.5f) > 4f ? 0.18f : 0f), -0.38f + (i % 3) * 0.12f), 0.22f, new Vector3((i * 31) % 20, i * 50f, 0));
            k.Shine(p, MeshFactory.Quad, new Vector3(0, 1.75f, 0.2f), new Vector3(4f, 2.2f, 1f), gold.WithAlpha(0.42f));
            s.Flame(new Vector3(0, 0.36f, 0.5f), 0.4f, 3.6f, 1.2f);
            k.Lamp(s.Live, new Vector3(0, 2.3f, -0.5f), gold, 4f, 1.2f);
            stage.Fx.Motes(s.Live, new Vector3(0, 2.0f, 0.5f), new Vector3(1.8f, 1.0f, 0.8f), gold.WithAlpha(0.95f), 12f, 0.06f);
            Candles(s, new Vector3(-2.3f, 0, 0.6f), 4, 5, 3f);
            Candles(s, new Vector3(2.3f, 0, 0.6f), 4, 11, 3f);
            s.Finish();
        }

        private static Mesh BowlMesh => ShapeMeshes.Lathe("GD_StageBowl", new[]
        {
            new Vector2(0.22f, 0f), new Vector2(0.5f, 0.06f), new Vector2(0.82f, 0.24f), new Vector2(1.0f, 0.5f), new Vector2(0.9f, 0.5f), new Vector2(0.72f, 0.4f),
        }, 24, false);
    }
}
