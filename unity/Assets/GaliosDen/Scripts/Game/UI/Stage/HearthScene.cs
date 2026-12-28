using GaliosDen.Game.Art;
using GaliosDen.Game.Characters;
using GaliosDen.Game.World;
using UnityEngine;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The family's hearth over the Today page: the fire is as big as the streak
    /// (cold ash and one ember when there is none), seven candles on the mantel
    /// are the days of this week, lit where the gift was taken, and today's gift
    /// waits tied up on the bench until it is claimed.
    /// </summary>
    public static class HearthScene
    {
        public static void Build(SceneStage stage, int streak, bool[] week, int today, bool gift, Color crest)
        {
            float warmth = streak <= 0 ? 0f : 0.45f + 0.55f * Mathf.Clamp01(streak / 7f);
            var fire = Palette.Torch;
            var mood = StageMood.Den;
            mood.Back = Palette.Hex(0x150E1C);
            mood.AmbientTop = Color.Lerp(Palette.Hex(0x4C4068), fire, 0.14f * warmth);
            mood.AmbientBottom = Color.Lerp(Palette.Hex(0x33263F), fire, 0.2f * warmth);
            mood.Rim = Color.Lerp(Palette.Hex(0xB9A4E8), fire, 0.5f * warmth);
            mood.KeyIntensity = 0.42f;
            mood.Corner = 0.3f;
            if (!stage.Begin(mood)) return;
            stage.Drift = 0.09f;

            var s = new StageKit(stage);
            var k = s.K;
            var p = s.Still;
            var stone = Palette.Hex(0x7A6E90);
            var dark = Palette.Hex(0x453B58);
            var light = Color.Lerp(stone, Color.white, 0.2f);

            // The room: boards underfoot, a plastered wall with timber in it.
            for (int i = 0; i < 5; i++) k.Box(p, new Vector3(0f, -0.06f, -1.2f + i * 0.75f), new Vector3(18f, 0.1f, 0.71f), Color.Lerp(StageKit.WoodDark, StageKit.Wood, 0.2f + 0.16f * (i % 3)));
            k.Box(p, new Vector3(0f, 1.8f, 2.1f), new Vector3(18f, 3.8f, 0.3f), Palette.Hex(0x4B3F60));
            k.Box(p, new Vector3(0f, 0.32f, 1.9f), new Vector3(18f, 0.7f, 0.12f), StageKit.WoodDark);
            for (int i = -3; i <= 3; i++) if (i != 0) k.Box(p, new Vector3(i * 1.95f, 1.8f, 1.9f), new Vector3(0.22f, 3.8f, 0.16f), StageKit.WoodDark);

            // The chimney breast, block on block, round a mouth of soot.
            var random = new System.Random(4);
            for (int row = 0; row < 6; row++)
            {
                for (int i = -2; i <= 2; i++)
                {
                    float x = i * 0.62f + (row % 2) * 0.12f;
                    if (row < 3 && Mathf.Abs(x) < 0.8f) continue;
                    k.Solid(p, GalioShapes.Block, new Vector3(x, 0.24f + row * 0.47f, 1.5f), new Vector3(0.6f, 0.45f, 0.62f), Color.Lerp(dark, stone, 0.3f + 0.7f * (float)random.NextDouble()));
                }
            }

            k.Box(p, new Vector3(0f, 0.7f, 1.78f), new Vector3(1.7f, 1.5f, 0.1f), Palette.Hex(0x1A1018));
            for (int side = -1; side <= 1; side += 2) k.Solid(p, GalioShapes.Block, new Vector3(side * 0.9f, 0.7f, 1.12f), new Vector3(0.3f, 1.42f, 0.3f), light);
            k.Solid(p, GalioShapes.Block, new Vector3(0f, 0.05f, 0.92f), new Vector3(2.5f, 0.16f, 0.9f), light);
            k.Solid(p, GalioShapes.Block, new Vector3(0f, 1.56f, 1.02f), new Vector3(3.1f, 0.2f, 0.72f), StageKit.WoodLight);
            k.Solid(p, GalioShapes.Block, new Vector3(0f, 1.42f, 1.08f), new Vector3(2.5f, 0.12f, 0.5f), StageKit.Wood);

            // The house's cloth over the mantel.
            k.Box(p, new Vector3(0f, 2.36f, 1.14f), new Vector3(1.02f, 0.92f, 0.04f), Color.Lerp(crest, Color.black, 0.1f));
            k.Box(p, new Vector3(0f, 2.8f, 1.12f), new Vector3(1.24f, 0.08f, 0.08f), Palette.Hex(0xD9A441));
            k.Box(p, new Vector3(0f, 2.34f, 1.1f), new Vector3(0.36f, 0.36f, 0.04f), Palette.Hex(0xE8C870), new Vector3(0f, 0f, 45f), 0.15f);

            // Logs, and what burns on them.
            var bark = Color.Lerp(StageKit.WoodDark, Color.black, streak > 0 ? 0.35f : 0.15f);
            k.Can(p, new Vector3(-0.1f, 0.22f, 1.24f), new Vector3(0.2f, 0.5f, 0.2f), bark, new Vector3(0f, 14f, 90f));
            k.Can(p, new Vector3(0.1f, 0.22f, 1.44f), new Vector3(0.2f, 0.5f, 0.2f), bark, new Vector3(0f, -12f, 90f));
            k.Can(p, new Vector3(0f, 0.4f, 1.34f), new Vector3(0.18f, 0.46f, 0.18f), bark, new Vector3(0f, 28f, 90f));
            k.Solid(p, GalioShapes.Lump, new Vector3(0f, 0.14f, 1.3f), new Vector3(1.1f, 0.14f, 0.5f), Palette.Hex(0x3A2E3C));
            for (int i = 0; i < 5; i++) k.Ball(p, new Vector3(-0.36f + i * 0.18f, 0.2f, 1.08f + 0.05f * (i % 2)), Vector3.one * 0.07f, Palette.Hex(0xFF6A2C), default, streak > 0 ? 0.9f : 0.35f);
            if (streak > 0)
            {
                s.Flame(new Vector3(0f, 0.4f, 1.3f), 0.62f * warmth, 6.5f, 1.9f * warmth);
                s.Flame(new Vector3(-0.32f, 0.34f, 1.34f), 0.36f * warmth, 0f, 0f);
                s.Flame(new Vector3(0.33f, 0.34f, 1.32f), 0.4f * warmth, 0f, 0f);
                k.Pool(s.Live, new Vector3(0f, 0.01f, 0f), 4.6f, fire.WithAlpha(0.32f * warmth));
            }
            else
            {
                s.Flame(new Vector3(0.05f, 0.24f, 1.12f), 0.12f, 3f, 0.6f);
            }

            // The week on the mantel; today's candle is the tall one in a brass dish.
            for (int i = 0; i < 7; i++)
            {
                var at = new Vector3((i - 3) * 0.4f, 1.66f, 0.84f);
                bool now = i == today;
                if (now) k.Can(p, at + Vector3.up * 0.012f, new Vector3(0.3f, 0.02f, 0.3f), Palette.Hex(0xE2A93C), default, 0.2f);
                s.Candle(p, at, now ? 0.36f : 0.2f + 0.05f * ((i * 3) % 4), 0.11f, week[i], now && week[i] ? 1.6f : 0f, 0.8f);
            }

            // Left of the fire: the bench, with the gift while it waits. Right: wood for the week and a kettle.
            k.Box(p, new Vector3(-2.75f, 0.52f, 0.5f), new Vector3(1.5f, 0.1f, 0.56f), StageKit.WoodLight);
            for (int side = -1; side <= 1; side += 2) k.Box(p, new Vector3(-2.75f + side * 0.6f, 0.25f, 0.5f), new Vector3(0.12f, 0.5f, 0.46f), StageKit.Wood);
            if (gift) Gift(s, new Vector3(-2.75f, 0.57f, 0.46f), crest);
            else k.Solid(p, GalioShapes.Lump, new Vector3(-2.75f, 0.6f, 0.5f), new Vector3(0.7f, 0.1f, 0.4f), StageKit.Cloth);
            for (int row = 0; row < 3; row++)
            {
                for (int i = 0; i < 4 - row; i++)
                {
                    var at = new Vector3(2.35f + i * 0.34f + row * 0.17f, 0.17f + row * 0.29f, 0.9f);
                    k.Can(p, at, new Vector3(0.32f, 0.36f, 0.32f), StageKit.Wood, new Vector3(90f, 0f, 0f));
                    k.Can(p, at + new Vector3(0f, 0f, -0.365f), new Vector3(0.24f, 0.008f, 0.24f), Palette.Hex(0xD6A878), new Vector3(90f, 0f, 0f));
                }
            }

            s.Lantern(p, new Vector3(4.1f, 0f, 0.6f), 0.55f, Palette.Torch, 2.4f, 0.8f);
            s.Barrel(p, new Vector3(-4.3f, 0f, 0.9f), 0.95f);
            s.Finish();
            DenScenes.Frame(stage, 2.75f, 1.36f);
        }

        /// <summary>A chest-sized parcel in the house's colour with a gold ribbon, breathing a little light.</summary>
        private static void Gift(StageKit s, Vector3 at, Color crest)
        {
            var k = s.K;
            var gold = Palette.Hex(0xFFCB52);
            var box = Color.Lerp(crest, Color.white, 0.08f);
            k.Box(s.Still, at + new Vector3(0f, 0.27f, 0f), new Vector3(0.72f, 0.54f, 0.5f), box);
            k.Box(s.Still, at + new Vector3(0f, 0.58f, 0f), new Vector3(0.8f, 0.12f, 0.58f), Color.Lerp(box, Color.white, 0.14f));
            k.Box(s.Still, at + new Vector3(0f, 0.33f, -0.02f), new Vector3(0.14f, 0.64f, 0.58f), gold, default, 0.2f);
            for (int side = -1; side <= 1; side += 2) k.Ball(s.Still, at + new Vector3(side * 0.13f, 0.74f, 0f), new Vector3(0.26f, 0.15f, 0.12f), gold, new Vector3(0f, 0f, side * 28f), 0.25f);
            k.Ball(s.Still, at + new Vector3(0f, 0.69f, -0.02f), Vector3.one * 0.12f, gold, default, 0.3f);
            var warm = Palette.Hex(0xFF9A4A).WithAlpha(0.36f);
            var halo = k.LiveShine(s.Live, MeshFactory.Quad, at + new Vector3(0f, 0.4f, 0.3f), Vector3.one * 2.4f, warm);
            s.Stage.Moves.Pulse(halo.GetComponent<Renderer>(), warm, 0.4f, 2.2f, 0f);
        }
    }
}
