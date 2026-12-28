using GaliosDen.Game.Art;
using GaliosDen.Game.Characters;
using UnityEngine;

namespace GaliosDen.Game.World
{
    /// <summary>
    /// What stands left and right of the Hall when the window is wider than a
    /// phone: more forest, more mountains, more ground, two lanterns by the
    /// path and fireflies between the trees. A phone never builds it; a window
    /// pulled wide builds it once, and one pulled narrow again puts it away.
    /// Nothing here stands in the strip a phone sees, so the picture in the
    /// middle is the same at every shape.
    /// </summary>
    public sealed class HallSides : MonoBehaviour
    {
        /// <summary>Width over height above which the sides are seen. Every phone held upright is under it (390x664 is 0.59).</summary>
        public const float WideAspect = 0.68f;

        private static readonly Color Grass = Palette.Hex(0x453252);
        private static readonly Color Rock = Palette.Hex(0x575068);
        private static readonly Color Mountain = Palette.Hex(0x4A3069);
        private static readonly Color MountainLit = Palette.Hex(0x7A4A94);
        private static readonly Color Pine = Palette.Hex(0x2B2146);
        private static readonly Color PineTop = Palette.Hex(0x4A3A66);
        private static readonly Color Bark = Palette.Hex(0x2A1E1A);

        private WorldKit _kit;
        private WorldFx _fx;
        private Camera _camera;
        private GameObject _place;
        private WorldBaker.Baked _baked;

        /// <summary>True while the wide forest is standing.</summary>
        public bool Shown => _place != null && _place.activeSelf;

        public static HallSides Create(Transform hall, WorldKit kit, WorldFx fx)
        {
            var sides = hall.gameObject.AddComponent<HallSides>();
            sides._kit = kit;
            sides._fx = fx;
            return sides;
        }

        private void OnEnable() => LateUpdate();

        private void LateUpdate()
        {
            if (_kit == null) return;
            if (_camera == null) _camera = Camera.main;
            if (_camera == null) return;
            bool wide = _camera.aspect > WideAspect;
            if (wide != Shown) Show(wide);
        }

        /// <summary>Builds the sides on first use and shows them, or puts them away.</summary>
        public void Show(bool on)
        {
            if (on && _place == null) Build();
            if (_place != null) _place.SetActive(on);
        }

        private void OnDestroy()
        {
            if (_baked != null) _baked.Release();
        }

        private void Build()
        {
            _place = new GameObject("Sides");
            _place.transform.SetParent(transform, false);
            var statics = new GameObject("Static").transform;
            statics.SetParent(_place.transform, false);
            Far(statics);
            Forest(statics);
            Clearing(statics);
            Lantern(statics, new Vector3(-7.7f, 0f, 2.6f), 1f);
            Lantern(statics, new Vector3(6.9f, 0f, 1.5f), -1f);
            _baked = WorldBaker.Bake(statics, _kit.Art);
            for (int side = -1; side <= 1; side += 2)
            {
                _fx.Motes(_place.transform, new Vector3(side * 11.5f, 1.3f, 2.5f), new Vector3(13f, 2.2f, 9f), Palette.Hex(0xD8FF7A).WithAlpha(0.7f), 5f, 0.08f);
            }
        }

        /// <summary>Ground out to the sky, the mountains going on, and stars over them.</summary>
        private void Far(Transform s)
        {
            // Under the Hall's own ground by more than a depth buffer can mix up.
            _kit.Prism(s, 18, new Vector3(0f, -0.2f, 6f), new Vector3(84f, 0.2f, 84f), Grass);

            Peak(s, new Vector3(-26f, -1f, 26f), new Vector3(17f, 8.6f, 17f), 0.05f);
            Peak(s, new Vector3(-34f, -1f, 14f), new Vector3(18f, 9.6f, 18f), 0f);
            Peak(s, new Vector3(-21.5f, -1f, 19f), new Vector3(12f, 5.4f, 12f), 0.32f);
            Peak(s, new Vector3(28f, -1f, 24f), new Vector3(18f, 9f, 18f), 0.02f);
            Peak(s, new Vector3(34f, -1f, 12f), new Vector3(17f, 8.6f, 17f), 0.1f);
            Peak(s, new Vector3(22.5f, -1f, 18f), new Vector3(12f, 5.2f, 12f), 0.34f);

            var random = new System.Random(41);
            for (int i = 0; i < 22; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float x = side * (16.5f + 18f * (float)random.NextDouble());
                float y = 10f + 16f * (float)random.NextDouble();
                float z = Mathf.Sqrt(42.5f * 42.5f - x * x);
                var size = Vector3.one * (0.22f + 0.28f * (float)random.NextDouble());
                _kit.Shine(s, MeshFactory.Quad, new Vector3(x, y, z), size, Color.white.WithAlpha(0.7f), new Vector3(0f, Mathf.Atan2(x, z) * Mathf.Rad2Deg, 0f));
            }
        }

        private void Peak(Transform s, Vector3 at, Vector3 size, float light) =>
            _kit.Solid(s, GalioShapes.Finial, at + Vector3.up * size.y * 0.5f, new Vector3(size.x * 0.78f, size.y, size.z * 0.78f), Color.Lerp(Mountain, MountainLit, light), new Vector3(0f, 28f + at.x * 1.6f, 0f));

        /// <summary>Two woods closing in on the clearing, thick at the back, a few tall trees at the front to frame it.</summary>
        private void Forest(Transform s)
        {
            var random = new System.Random(23);
            float Next(float from, float to) => from + (to - from) * (float)random.NextDouble();
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 17; i++) Tree(s, new Vector3(side * Next(10.5f, 31f), 0f, Next(10f, 22f)), Next(2.6f, 4.6f), Next(-6f, 6f));
                for (int i = 0; i < 8; i++) Tree(s, new Vector3(side * Next(10.2f, 21f), 0f, Next(3.5f, 10f)), Next(2.6f, 4.4f), Next(-6f, 6f));
            }

            // The front row, set by hand: at 4:3, 16:10 and 21:9 one of them stands at the window's edge.
            Tree(s, new Vector3(-9.3f, 0f, 1.9f), 4.4f, 3f);
            Tree(s, new Vector3(-11.6f, 0f, -0.9f), 5.4f, -3f);
            Tree(s, new Vector3(-14.6f, 0f, 1.6f), 4.8f, 4f);
            Tree(s, new Vector3(-17.4f, 0f, -1.8f), 5.8f, 0f);
            Tree(s, new Vector3(8.4f, 0f, 2.6f), 4.0f, -4f);
            Tree(s, new Vector3(10.0f, 0f, -0.6f), 5.2f, 3f);
            Tree(s, new Vector3(13.0f, 0f, 1.4f), 4.6f, -2f);
            Tree(s, new Vector3(15.8f, 0f, -2.0f), 5.8f, 2f);
        }

        private void Tree(Transform s, Vector3 at, float height, float lean)
        {
            var tree = _kit.Pivot(s, "Pine", at, new Vector3(0f, at.x * 31f, lean * 0.5f));
            _kit.Can(tree, Vector3.up * height * 0.15f, new Vector3(0.05f * height, height * 0.15f, 0.05f * height), Bark);
            for (int t = 0; t < 3; t++)
            {
                float w = height * (0.5f - t * 0.12f);
                _kit.Cone(tree, Vector3.up * (height * (0.45f + t * 0.24f)), new Vector3(w, height * 0.42f, w), Color.Lerp(Pine, PineTop, t * 0.3f), new Vector3(0f, t * 23f, 0f));
            }

            if (at.z < 6f) _kit.Shadow(s, new Vector3(at.x, 0.02f, at.z), height * 0.55f, 0.55f);
        }

        /// <summary>Stones, tufts and stumps on the open ground between the fire and the trees.</summary>
        private void Clearing(Transform s)
        {
            var random = new System.Random(17);
            float Next(float from, float to) => from + (to - from) * (float)random.NextDouble();
            for (int i = 0; i < 16; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                var at = new Vector3(side * Next(6.4f, 17f), 0.12f, Next(-7.5f, 6f));
                float size = Next(0.55f, 1.5f);
                _kit.Rock(s, i, at, new Vector3(0.95f, 0.6f, 0.85f) * size, Color.Lerp(Rock, Grass, Next(0f, 0.35f)), new Vector3(0f, i * 53f, 0f));
                _kit.Shadow(s, new Vector3(at.x, 0.02f, at.z), 1.7f * size, 0.55f);
            }

            for (int i = 0; i < 46; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                var at = new Vector3(side * Next(5.8f, 17f), 0f, Next(-7f, 8f));
                float h = Next(0.22f, 0.5f);
                for (int b = 0; b < 3; b++)
                {
                    _kit.Cone(s, at + new Vector3((b - 1) * 0.1f, h * 0.5f, (b & 1) * 0.07f), new Vector3(0.1f, h, 0.1f), Color.Lerp(Grass, Palette.Hex(0x7A5E86), 0.4f), new Vector3((b - 1) * 14f, 0f, (b - 1) * 18f));
                }
            }

            Foreground(s);
            foreach (var at in new[] { new Vector3(-8.9f, 0f, -2.6f), new Vector3(8.2f, 0f, -2.9f), new Vector3(-13.2f, 0f, -3.6f), new Vector3(13.4f, 0f, -3.8f) })
            {
                _kit.Prism(s, 9, at + Vector3.up * 0.2f, new Vector3(0.8f, 0.4f, 0.8f), Palette.Hex(0x3C2A2C), new Vector3(0f, at.x * 17f, 0f));
                _kit.Prism(s, 9, at + Vector3.up * 0.41f, new Vector3(0.66f, 0.05f, 0.66f), Palette.Hex(0x8A6456), new Vector3(0f, at.x * 17f, 0f));
                _kit.Shadow(s, at + Vector3.up * 0.02f, 1.5f, 0.55f);
            }
        }

        /// <summary>The ground nearest the camera, left and right of the cards: flat stones, a few rocks, grass and pale mushrooms.</summary>
        private void Foreground(Transform s)
        {
            var random = new System.Random(31);
            float Next(float from, float to) => from + (to - from) * (float)random.NextDouble();
            // Middle of each group; the middle strip the cards cover runs from about -3.6 to 1.6 this close.
            var groups = new[]
            {
                new Vector3(-5.6f, 0f, -6.4f), new Vector3(3.9f, 0f, -6.7f), new Vector3(-7.4f, 0f, -4.3f), new Vector3(5.6f, 0f, -4.4f),
                new Vector3(-9.8f, 0f, -5.6f), new Vector3(8.0f, 0f, -5.8f), new Vector3(-5.9f, 0f, -2.3f), new Vector3(4.6f, 0f, -2.0f),
            };
            for (int g = 0; g < groups.Length; g++)
            {
                var at = groups[g];
                float turn = Next(0f, 360f);
                _kit.Prism(s, 6, at + Vector3.up * 0.015f, new Vector3(1.1f, 0.05f, 0.85f), Color.Lerp(Rock, Grass, 0.45f), new Vector3(0f, turn, 0f));
                _kit.Prism(s, 6, at + new Vector3(0.95f, 0.012f, 0.35f), new Vector3(0.7f, 0.045f, 0.6f), Color.Lerp(Rock, Grass, 0.55f), new Vector3(0f, turn + 41f, 0f));
                float size = Next(0.4f, 0.7f);
                var rock = at + new Vector3(-0.95f, 0.08f, Next(-0.2f, 0.5f));
                _kit.Rock(s, g + 3, rock, new Vector3(0.95f, 0.6f, 0.85f) * size, Color.Lerp(Rock, Grass, 0.2f), new Vector3(0f, turn, 0f));
                _kit.Shadow(s, new Vector3(rock.x, 0.02f, rock.z), 1.7f * size, 0.5f);
                for (int t = 0; t < 4; t++)
                {
                    float angle = turn + t * 97f;
                    var tuft = at + Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, 0f, Next(0.7f, 1.5f));
                    float h = Next(0.16f, 0.32f);
                    for (int b = 0; b < 3; b++)
                    {
                        _kit.Cone(s, tuft + new Vector3((b - 1) * 0.07f, h * 0.5f, (b & 1) * 0.05f), new Vector3(0.07f, h, 0.07f), Color.Lerp(Grass, Palette.Hex(0x7A5E86), 0.5f), new Vector3((b - 1) * 14f, 0f, (b - 1) * 18f));
                    }
                }

                if (g % 2 != 0) continue;
                for (int m = 0; m < 3; m++)
                {
                    var foot = at + new Vector3(0.35f + m * 0.17f, 0f, 0.75f + (m & 1) * 0.16f);
                    float tall = 0.14f + m * 0.05f;
                    _kit.Can(s, foot + Vector3.up * tall * 0.5f, new Vector3(0.05f, tall * 0.5f, 0.05f), Palette.Hex(0xCDB9C9));
                    _kit.Cone(s, foot + Vector3.up * (tall + 0.03f), new Vector3(0.2f, 0.11f, 0.2f), Palette.Hex(0x4FB8B0), default, 0.35f);
                }
            }
        }

        /// <summary>A lantern on a post, its arm to the path: the fire's warmth carried to the dark at the sides.</summary>
        private void Lantern(Transform s, Vector3 at, float inward)
        {
            var amber = Palette.Hex(0xFFB45A);
            _kit.Box(s, at + Vector3.up * 0.9f, new Vector3(0.13f, 1.8f, 0.13f), Palette.Wood, new Vector3(0f, 12f, 1.5f));
            _kit.Box(s, at + new Vector3(inward * 0.24f, 1.68f, 0f), new Vector3(0.62f, 0.09f, 0.09f), Palette.Wood);
            var lamp = at + new Vector3(inward * 0.46f, 1.34f, 0f);
            _kit.Box(s, lamp + Vector3.up * 0.26f, new Vector3(0.03f, 0.14f, 0.03f), Bark);
            _kit.Prism(s, 6, lamp, new Vector3(0.24f, 0.32f, 0.24f), Palette.Hex(0xFF9A2E), default, 0.55f);
            for (int side = 0; side < 4; side++)
            {
                var rib = Quaternion.Euler(0f, 45f + side * 90f, 0f) * new Vector3(0f, 0f, 0.13f);
                _kit.Box(s, lamp + rib, new Vector3(0.03f, 0.34f, 0.03f), Bark, new Vector3(0f, 45f + side * 90f, 0f));
            }

            _kit.Prism(s, 6, lamp + Vector3.up * 0.18f, new Vector3(0.36f, 0.06f, 0.36f), Bark);
            _kit.Prism(s, 6, lamp - Vector3.up * 0.18f, new Vector3(0.34f, 0.05f, 0.34f), Bark);
            _kit.Halo(s, lamp - Vector3.forward * 0.25f, 2.1f, amber.WithAlpha(0.42f));
            _kit.Pool(s, new Vector3(lamp.x, 0.03f, lamp.z), 3.6f, amber.WithAlpha(0.3f));
            _kit.Shadow(s, new Vector3(at.x, 0.02f, at.z), 0.8f, 0.5f);
        }
    }
}
