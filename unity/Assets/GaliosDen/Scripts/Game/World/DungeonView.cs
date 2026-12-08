using System.Collections.Generic;
using GaliosDen.Game.Art;
using GaliosDen.Game.Fx;
using UnityEngine;

namespace GaliosDen.Game.World
{
    /// <summary>The look of one floor. Every third floor burns red: Galio is near.</summary>
    public readonly struct FloorTheme
    {
        public FloorTheme(string name, Color stone, Color stoneLight, Color stoneDark, Color banner, Color fog, Color torch, Color ambientTop, Color ambientBottom)
        {
            Name = name;
            Stone = stone;
            StoneLight = stoneLight;
            StoneDark = stoneDark;
            Banner = banner;
            Fog = fog;
            Torch = torch;
            AmbientTop = ambientTop;
            AmbientBottom = ambientBottom;
        }

        public string Name { get; }
        public Color Stone { get; }
        public Color StoneLight { get; }
        public Color StoneDark { get; }
        public Color Banner { get; }
        public Color Fog { get; }
        public Color Torch { get; }
        public Color AmbientTop { get; }
        public Color AmbientBottom { get; }

        private static readonly FloorTheme[] Cycle =
        {
            new FloorTheme("The Crypt", Palette.Hex(0x3B3350), Palette.Hex(0x524670), Palette.Hex(0x2A2339), Palette.HeroTunic,
                Palette.Hex(0x1E1630), Palette.Torch, Palette.Hex(0x4A3F6B), Palette.Hex(0x1A1424)),
            new FloorTheme("The Mossy Halls", Palette.Hex(0x34443F), Palette.Hex(0x4B6359), Palette.Hex(0x232E2A), Palette.Hex(0x7CF29A),
                Palette.Hex(0x14201C), Palette.Hex(0xFFC46B), Palette.Hex(0x3C5A4E), Palette.Hex(0x111A17)),
            new FloorTheme("Galio's Gate", Palette.Hex(0x4A2E2E), Palette.Hex(0x6A4040), Palette.Hex(0x2E1C1C), Palette.Hex(0xFF5D73),
                Palette.Hex(0x2A1010), Palette.Flame, Palette.Hex(0x6B3434), Palette.Hex(0x1E0C0C)),
        };

        public static FloorTheme For(int floor) => Cycle[(floor - 1) % Cycle.Length];
    }

    /// <summary>
    /// An endless corridor built from 4-unit segments ahead of the hero and
    /// recycled behind. Segment content is seeded by its index, so walking back
    /// and forth always shows the same stones.
    /// </summary>
    public sealed class DungeonView : MonoBehaviour
    {
        public const float SegmentLength = 4f;
        public const float HalfWidth = 3f;
        private const int Behind = 2;
        private const int Ahead = 11;

        private readonly Dictionary<int, GameObject> _segments = new Dictionary<int, GameObject>();
        private ModelKit _kit;
        private FxFactory _fx;
        private FloorTheme _theme;
        private Transform _stairs;

        public FloorTheme Theme => _theme;

        public void Initialise(ModelKit kit, FxFactory fx)
        {
            _kit = kit;
            _fx = fx;
            ApplyTheme(FloorTheme.For(1));
        }

        public void ApplyTheme(FloorTheme theme)
        {
            _theme = theme;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = theme.Fog;
            RenderSettings.fogStartDistance = 9f;
            RenderSettings.fogEndDistance = 34f;
            Shader.SetGlobalColor("_GD_AmbientTop", theme.AmbientTop);
            Shader.SetGlobalColor("_GD_AmbientBottom", theme.AmbientBottom);
            Shader.SetGlobalColor("_GD_RimColor", Color.Lerp(theme.Torch, Color.white, 0.4f));
            if (Camera.main != null) Camera.main.backgroundColor = theme.Fog;

            foreach (var segment in _segments.Values) Destroy(segment);
            _segments.Clear();
        }

        /// <summary>Builds segments around the given z and drops the ones far behind.</summary>
        public void Follow(float z)
        {
            int current = Mathf.FloorToInt(z / SegmentLength);
            for (int i = current - Behind; i <= current + Ahead; i++)
            {
                if (!_segments.ContainsKey(i)) _segments[i] = BuildSegment(i);
            }

            var stale = new List<int>();
            foreach (var key in _segments.Keys)
            {
                if (key < current - Behind - 1 || key > current + Ahead + 2) stale.Add(key);
            }

            foreach (var key in stale)
            {
                Destroy(_segments[key]);
                _segments.Remove(key);
            }
        }

        /// <summary>A glowing stairway down, placed at the end of a cleared floor.</summary>
        public void ShowStairs(float z)
        {
            HideStairs();
            _stairs = new GameObject("Stairs").transform;
            _stairs.SetParent(transform, false);
            _stairs.position = new Vector3(0, 0, z);
            var k = _kit;
            k.Box(_stairs, new Vector3(-1.5f, 1.6f, 0), new Vector3(0.7f, 3.2f, 0.7f), _theme.StoneDark);
            k.Box(_stairs, new Vector3(1.5f, 1.6f, 0), new Vector3(0.7f, 3.2f, 0.7f), _theme.StoneDark);
            k.Box(_stairs, new Vector3(0, 3.35f, 0), new Vector3(3.8f, 0.5f, 0.8f), _theme.StoneLight);
            k.Glow(_stairs, new Vector3(0, 1.45f, 0.2f), new Vector3(2.3f, 2.9f, 0.05f), Color.Lerp(_theme.Fog, Color.black, 0.7f), PrimitiveType.Cube);
            for (int i = 0; i < 4; i++)
            {
                k.Glow(_stairs, new Vector3(0, 0.05f - i * 0.12f, 0.6f + i * 0.45f), new Vector3(2.2f, 0.06f, 0.08f), _theme.Torch, PrimitiveType.Cube);
            }

            k.Glow(_stairs, new Vector3(0, 3.35f, -0.42f), new Vector3(0.5f, 0.3f, 0.05f), Palette.GalioGlow, PrimitiveType.Cube);
            var light = new GameObject("StairLight").AddComponent<Light>();
            light.transform.SetParent(_stairs, false);
            light.transform.localPosition = new Vector3(0, 1.2f, -0.6f);
            light.type = LightType.Point;
            light.color = _theme.Torch;
            light.range = 6f;
            light.intensity = 2.2f;
            _fx.Sparkle(_stairs.position + new Vector3(0, 0.4f, 0), _theme.Torch, 1.2f, 24);
        }

        public void HideStairs()
        {
            if (_stairs != null) Destroy(_stairs.gameObject);
            _stairs = null;
        }

        private GameObject BuildSegment(int index)
        {
            var root = new GameObject("Segment " + index).transform;
            root.SetParent(transform, false);
            root.localPosition = new Vector3(0, 0, index * SegmentLength);
            var random = new System.Random(index * 7919 + 17);
            var k = _kit;
            var t = _theme;

            // Flagstones.
            for (int x = -1; x <= 1; x++)
            {
                for (int z = 0; z < 2; z++)
                {
                    var tone = Color.Lerp(t.Stone, t.StoneLight, (float)random.NextDouble() * 0.6f);
                    float h = 0.28f + (float)random.NextDouble() * 0.05f;
                    k.Box(root, new Vector3(x * 2f, -h * 0.5f, z * 2f + 1f), new Vector3(1.92f, h, 1.92f), tone);
                }
            }

            // Walls: big offset bricks.
            for (int side = -1; side <= 1; side += 2)
            {
                for (int row = 0; row < 4; row++)
                {
                    float offset = row % 2 == 0 ? 0 : 1f;
                    for (int b = 0; b < 3; b++)
                    {
                        float zc = -1f + offset + b * 2f;
                        if (zc < -0.01f || zc > SegmentLength + 0.01f) continue;
                        var tone = Color.Lerp(t.StoneDark, t.Stone, (float)random.NextDouble() * 0.7f);
                        float depth = 0.7f + (float)random.NextDouble() * 0.15f;
                        k.Box(root, new Vector3(side * (HalfWidth + 0.45f), 0.6f + row * 1.2f, zc), new Vector3(depth, 1.12f, 1.92f), tone);
                    }
                }
            }

            // Pillars and an arch on every segment edge.
            for (int side = -1; side <= 1; side += 2)
            {
                k.Box(root, new Vector3(side * (HalfWidth - 0.1f), 2.4f, 0), new Vector3(0.75f, 4.8f, 0.75f), t.StoneDark);
                k.Box(root, new Vector3(side * (HalfWidth - 0.1f), 4.85f, 0), new Vector3(0.95f, 0.3f, 0.95f), t.StoneLight);
                k.Box(root, new Vector3(side * (HalfWidth - 0.1f), 0.15f, 0), new Vector3(0.95f, 0.3f, 0.95f), t.StoneLight);
            }

            if (index % 2 == 0)
            {
                k.Box(root, new Vector3(0, 5.2f, 0), new Vector3(2 * HalfWidth + 0.8f, 0.5f, 0.8f), t.StoneDark);
            }

            // Torches on alternate pillars, with real light.
            if (index % 2 == 1)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    var bracket = k.Pivot(root, "Torch", new Vector3(side * (HalfWidth - 0.55f), 2.6f, 0));
                    k.Box(bracket, Vector3.zero, new Vector3(0.12f, 0.5f, 0.12f), Palette.Wood, new Vector3(0, 0, -20 * side));
                    k.Glow(bracket, new Vector3(-0.08f * side, 0.32f, 0), new Vector3(0.18f, 0.24f, 0.18f), t.Torch);
                    var flame = k.Pivot(bracket, "Flame", new Vector3(-0.08f * side, 0.4f, 0));
                    _fx.TorchFlame(flame, t.Torch);
                    var light = new GameObject("TorchLight").AddComponent<Light>();
                    light.transform.SetParent(bracket, false);
                    light.transform.localPosition = new Vector3(-0.5f * side, 0.5f, 0);
                    light.type = LightType.Point;
                    light.color = t.Torch;
                    light.range = 7.5f;
                    light.intensity = 1.6f;
                    light.shadows = LightShadows.None;
                    bracket.gameObject.AddComponent<Flicker>().Bind(light);
                }
            }

            // Banners.
            if (index % 3 == 0)
            {
                int side = random.Next(2) == 0 ? -1 : 1;
                var banner = k.Pivot(root, "Banner", new Vector3(side * (HalfWidth - 0.05f), 4.2f, 2f));
                k.Box(banner, new Vector3(0, -0.9f, 0), new Vector3(0.05f, 1.8f, 1.0f), t.Banner);
                k.Box(banner, new Vector3(-0.03f * side, -0.9f, 0), new Vector3(0.02f, 0.5f, 0.5f), Palette.Gold, new Vector3(45, 0, 0), 0.2f);
                k.Box(banner, new Vector3(0, 0.02f, 0), new Vector3(0.08f, 0.08f, 1.2f), Palette.Wood);
            }

            // Props along the walls.
            int props = random.Next(1, 4);
            for (int i = 0; i < props; i++)
            {
                int side = random.Next(2) == 0 ? -1 : 1;
                float x = side * (HalfWidth - 0.55f - (float)random.NextDouble() * 0.35f);
                float z = 0.8f + (float)random.NextDouble() * 2.4f;
                Prop(root, random.Next(6), new Vector3(x, 0, z), random);
            }

            MeshBaker.Bake(root, _kit.Art.toon, _kit.Art.toonBaked);
            return root.gameObject;
        }

        private void Prop(Transform root, int kind, Vector3 at, System.Random random)
        {
            var k = _kit;
            var p = k.Pivot(root, "Prop", at, new Vector3(0, random.Next(360), 0));
            switch (kind)
            {
                case 0: // barrel
                    k.Can(p, new Vector3(0, 0.45f, 0), new Vector3(0.7f, 0.45f, 0.7f), Palette.Wood);
                    k.Ring(p, new Vector3(0, 0.2f, 0), new Vector3(0.78f, 0.4f, 0.78f), Palette.SteelDark);
                    k.Ring(p, new Vector3(0, 0.7f, 0), new Vector3(0.78f, 0.4f, 0.78f), Palette.SteelDark);
                    break;
                case 1: // crates
                    k.Box(p, new Vector3(0, 0.3f, 0), Vector3.one * 0.6f, Palette.Hex(0x7A5A40));
                    k.Box(p, new Vector3(0.1f, 0.82f, 0.05f), Vector3.one * 0.44f, Palette.Hex(0x8A6A4C), new Vector3(0, 25, 0));
                    break;
                case 2: // bones and a skull
                    k.Pill(p, new Vector3(0, 0.05f, 0), new Vector3(0.08f, 0.25f, 0.08f), Palette.Hex(0xE3DCC6), new Vector3(0, 0, 90));
                    k.Pill(p, new Vector3(0.1f, 0.05f, 0.15f), new Vector3(0.07f, 0.2f, 0.07f), Palette.Hex(0xE3DCC6), new Vector3(0, 40, 90));
                    k.Ball(p, new Vector3(-0.2f, 0.14f, -0.1f), Vector3.one * 0.26f, Palette.Hex(0xEDE6D3));
                    k.Ball(p, new Vector3(-0.25f, 0.16f, -0.21f), Vector3.one * 0.07f, Palette.Night);
                    k.Ball(p, new Vector3(-0.14f, 0.16f, -0.22f), Vector3.one * 0.07f, Palette.Night);
                    break;
                case 3: // gold pile
                    for (int i = 0; i < 5; i++)
                    {
                        k.Can(p, new Vector3((float)random.NextDouble() * 0.4f - 0.2f, 0.03f + i * 0.04f, (float)random.NextDouble() * 0.4f - 0.2f),
                            new Vector3(0.18f, 0.02f, 0.18f), Palette.Gold, emission: 0.3f);
                    }

                    break;
                case 4: // pot
                    k.Ball(p, new Vector3(0, 0.3f, 0), new Vector3(0.5f, 0.55f, 0.5f), Palette.Hex(0xB5651D));
                    k.Can(p, new Vector3(0, 0.6f, 0), new Vector3(0.26f, 0.06f, 0.26f), Palette.Hex(0x8E4E16));
                    break;
                default: // mushrooms
                    var cap = _theme.Banner;
                    k.Can(p, new Vector3(0, 0.12f, 0), new Vector3(0.08f, 0.12f, 0.08f), Palette.Hex(0xEDE6D3));
                    k.Ball(p, new Vector3(0, 0.26f, 0), new Vector3(0.28f, 0.14f, 0.28f), cap, emission: 0.5f);
                    k.Can(p, new Vector3(0.18f, 0.08f, 0.1f), new Vector3(0.05f, 0.08f, 0.05f), Palette.Hex(0xEDE6D3));
                    k.Ball(p, new Vector3(0.18f, 0.17f, 0.1f), new Vector3(0.18f, 0.09f, 0.18f), cap, emission: 0.5f);
                    break;
            }
        }
    }

    /// <summary>Torchlight that breathes: two noise octaves on intensity.</summary>
    public sealed class Flicker : MonoBehaviour
    {
        private Light _light;
        private float _base;
        private float _seed;

        public void Bind(Light light)
        {
            _light = light;
            _base = light.intensity;
            _seed = Random.value * 50f;
        }

        private void Update()
        {
            if (_light == null) return;
            float t = Time.time;
            float n = Mathf.PerlinNoise(_seed, t * 3.1f) * 0.7f + Mathf.PerlinNoise(_seed + 9, t * 9.7f) * 0.3f;
            _light.intensity = _base * (0.75f + n * 0.5f);
        }
    }
}
