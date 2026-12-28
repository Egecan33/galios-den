using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Meta;
using GaliosDen.Game.Art;
using GaliosDen.Game.Characters;
using GaliosDen.Game.World;
using UnityEngine;

namespace GaliosDen.Game.UI
{
    /// <summary>How far the house has come: a level per building, the classes in the Barracks, the legacy's steps.</summary>
    public sealed class ManorState
    {
        public readonly int[] Levels = new int[8];
        public readonly bool[] Classes = new bool[5];
        public int Legacy;

        public int Level(BuildingId id) => Levels[(int)id];

        public static ManorState Of(Progression family)
        {
            var state = new ManorState();
            foreach (var info in ManorCatalog.All)
            {
                if (info.Id != BuildingId.Barracks) state.Levels[(int)info.Id] = family.Manor.Level(info.Id);
            }

            foreach (var info in HeroClassCatalog.All) state.Classes[(int)info.Id] = family.Manor.IsUnlocked(info.Id);
            state.Legacy = family.Legacy.TotalSteps;
            return state;
        }

        /// <summary>Whether one building looks the same in both.</summary>
        internal bool Same(ManorState other, int part)
        {
            if (other == null) return false;
            if (part == ManorScene.Tree) return Legacy == other.Legacy;
            if (part != (int)BuildingId.Barracks) return Levels[part] == other.Levels[part];
            for (int i = 0; i < Classes.Length; i++) if (Classes[i] != other.Classes[i]) return false;
            return true;
        }
    }

    /// <summary>
    /// The family's house on its hill at dusk (unity/DESIGN.md, "Screens"). Every
    /// building stands where it will always stand and is a function of its level:
    /// staked ground at none, then a little more with each step bought. The old
    /// tree behind the Barracks carries a lantern for every step of the legacy.
    /// </summary>
    public sealed class ManorScene
    {
        internal const int Tree = 8;

        private const float Terrace1 = 1.7f, Terrace2 = 3.5f;

        private static readonly Vector3[] Spots =
        {
            new Vector3(-4.7f, Terrace1, 4.7f), // Barracks
            new Vector3(-4.9f, 0f, -0.1f), // Forge
            new Vector3(4.6f, Terrace1, 4.7f), // Infirmary
            new Vector3(-3.35f, Terrace2, 9.0f), // Apothecary
            new Vector3(4.9f, 0f, -0.2f), // Training Yard
            new Vector3(0f, Terrace2, 9.2f), // Nursery: the house itself
            new Vector3(0f, 0f, 2.2f), // Family Vault: the door in the hill
            new Vector3(3.35f, Terrace2, 9.0f), // Map Room
            new Vector3(-7.4f, Terrace2 - 0.3f, 10.4f), // the tree
        };

        /// <summary>Half width and height a finger may land on, in metres.</summary>
        private static readonly Vector2[] Reach =
        {
            new Vector2(1.9f, 2.7f), new Vector2(1.9f, 2.7f), new Vector2(1.9f, 2.7f), new Vector2(1.1f, 3.6f),
            new Vector2(2.0f, 2.3f), new Vector2(1.7f, 3.6f), new Vector2(1.5f, 2.0f), new Vector2(1.1f, 4.0f), new Vector2(1.6f, 4f),
        };

        private static readonly Color Plaster = Palette.Hex(0xC9B49C);
        private static readonly Color PlasterDark = Palette.Hex(0x9C8878);
        private static readonly Color Stone = Palette.Hex(0x6F6680);
        private static readonly Color StoneLight = Palette.Hex(0x968BA4);
        private static readonly Color StoneDark = Palette.Hex(0x4B4260);
        private static readonly Color Slate = Palette.Hex(0x4A4F7A);
        private static readonly Color Grass = Palette.Hex(0x4F6B52);
        private static readonly Color GrassLight = Palette.Hex(0x6E8A5C);
        private static readonly Color Lit = Palette.Hex(0xFFC860);
        private static readonly Color Gold = Palette.Hex(0xE8B04A);

        private readonly SceneStage _stage;
        private readonly StageKit _s;
        private readonly WorldKit _k;
        private readonly Transform[] _parts = new Transform[9];
        private readonly float[] _pop = new float[9];
        private readonly List<Puff> _puffs = new List<Puff>();
        private ManorState _state;
        private float _aspect = 1.5f;
        private int _focus = -1;

        private ManorScene(SceneStage stage)
        {
            _stage = stage;
            _s = new StageKit(stage);
            _k = _s.K;
        }

        public ManorState State => _state;

        public BuildingId? Focused => _focus < 0 ? (BuildingId?)null : (BuildingId)_focus;

        /// <summary>Builds the hill and everything on it; null without the game's art.</summary>
        public static ManorScene Build(SceneStage stage, ManorState state)
        {
            var mood = StageMood.Dusk;
            mood.Back = Palette.Hex(0x3A2352);
            mood.AmbientTop = Palette.Hex(0x6E5C9C);
            mood.AmbientBottom = Palette.Hex(0x46324F);
            mood.Key = new Color(1f, 0.78f, 0.74f);
            mood.KeyIntensity = 0.78f;
            mood.KeyEuler = new Vector3(34f, 48f, 0f);
            mood.Corner = 0.18f;
            if (!stage.Begin(mood)) return null;
            var scene = new ManorScene(stage);
            scene.Hill();
            scene._s.Finish();
            for (int i = 0; i < scene._parts.Length; i++) scene.Raise(i, state);
            scene._state = state;
            stage.Ticked += scene.Tick;
            stage.Drift = 0.35f;
            return scene;
        }

        /// <summary>Rebuilds what changed since the last look; what was just built springs up.</summary>
        public void Update(ManorState state, bool celebrate)
        {
            for (int i = 0; i < _parts.Length; i++)
            {
                if (state.Same(_state, i)) continue;
                Raise(i, state);
                if (celebrate && !Motion.Reduced)
                {
                    _pop[i] = 0.0001f;
                    Dust(i);
                }
            }

            _state = state;
            _stage.Dirty();
        }

        // ---------- Camera and taps ----------

        /// <summary>The whole hill in a picture of this shape.</summary>
        public void Frame(float aspect)
        {
            _aspect = aspect;
            Aim(_focus, false);
        }

        /// <summary>Leans the camera toward a building, or back out with null. The words at the picture's foot stay clear of it.</summary>
        public void Focus(BuildingId? id)
        {
            _focus = id.HasValue ? (int)id.Value : -1;
            Aim(_focus, true);
        }

        private void Aim(int part, bool ease)
        {
            float wide = Mathf.InverseLerp(1.3f, 1.9f, _aspect);
            var eye = new Vector3(0f, 8.2f, -20f);
            var aim = new Vector3(0f, Mathf.Lerp(3.45f, 3.2f, wide), 4f);
            float fov = Mathf.Lerp(30.5f, 27f, wide);
            if (part >= 0)
            {
                var spot = Spots[part];
                var look = spot + new Vector3(0f, 0.55f, 0f);
                eye = Vector3.Lerp(eye, spot + new Vector3(0f, 3.4f, -13f), 0.62f);
                aim = Vector3.Lerp(aim, look, 0.86f);
                fov *= 0.86f;
            }

            if (ease) _stage.Ease(eye, aim, fov);
            else _stage.Look(eye, aim, fov);
        }

        /// <summary>The building's box on the picture, in canvas units from its middle.</summary>
        public Rect Zone(BuildingId id)
        {
            int part = (int)id;
            var foot = _stage.Place(Spots[part] + new Vector3(-Reach[part].x, -0.1f, 0f));
            var head = _stage.Place(Spots[part] + new Vector3(Reach[part].x, Reach[part].y, 0f));
            return Rect.MinMaxRect(foot.x, foot.y, head.x, head.y);
        }

        /// <summary>Where a marker hangs over the building.</summary>
        public Vector2 Crown(BuildingId id) => _stage.Place(Spots[(int)id] + new Vector3(0f, Reach[(int)id].y + 0.15f, 0f));

        private void Tick(float dt)
        {
            for (int i = 0; i < _pop.Length; i++)
            {
                if (_pop[i] <= 0f || _parts[i] == null) continue;
                _pop[i] += dt;
                float t = Mathf.Clamp01(_pop[i] / 0.55f);
                float over = 1f - Mathf.Exp(-7f * t) * Mathf.Cos(t * 11f);
                _parts[i].localScale = t >= 1f ? Vector3.one : new Vector3(Mathf.LerpUnclamped(1.14f, 1f, over), Mathf.LerpUnclamped(0.25f, 1f, over), Mathf.LerpUnclamped(1.14f, 1f, over));
                if (t >= 1f) _pop[i] = 0f;
            }

            for (int i = _puffs.Count - 1; i >= 0; i--)
            {
                var puff = _puffs[i];
                puff.Age += dt;
                float t = puff.Age / PuffSeconds;
                if (puff.Body == null || t >= 1f)
                {
                    if (puff.Body != null) UnityEngine.Object.Destroy(puff.Body.gameObject);
                    _puffs.RemoveAt(i);
                    continue;
                }

                float slow = 1f - (1f - t) * (1f - t);
                puff.Body.localPosition = puff.From + puff.Way * slow;
                puff.Body.localScale = Vector3.one * Mathf.Lerp(0.7f, 2.1f, slow);
                _k.Tint(puff.Face, DustColor.WithAlpha(0.55f * (1f - t)));
            }
        }

        private const float PuffSeconds = 0.75f;

        private static readonly Color DustColor = Palette.Hex(0xD9C3B4);

        private sealed class Puff
        {
            public Transform Body;
            public Renderer Face;
            public Vector3 From, Way;
            public float Age;
        }

        /// <summary>Dust rolling out from under a building that was just raised.</summary>
        private void Dust(int part)
        {
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f;
                var from = Spots[part] + new Vector3(Mathf.Cos(a) * 0.9f, 0.25f, -0.9f + Mathf.Sin(a) * 0.3f);
                var body = _k.LiveHaze(_s.Live, MeshFactory.Quad, from, Vector3.one * 0.7f, DustColor.WithAlpha(0.55f));
                _stage.Adopt(body);
                _puffs.Add(new Puff { Body = body, Face = body.GetComponent<Renderer>(), From = from, Way = new Vector3(Mathf.Cos(a) * 1.5f, 0.25f + (i % 3) * 0.25f, -0.3f) });
            }
        }

        // ---------- Ground ----------

        private void Hill()
        {
            var p = _s.Still;
            _s.Sky(80f, new[] { -22f, 2f, 9f, 20f, 36f, 58f }, new[]
            {
                Palette.Hex(0xE88A78), Palette.Hex(0xE88A78), Palette.Hex(0xB8618A), Palette.Hex(0x6E4488), Palette.Hex(0x3E2C66), Palette.Hex(0x271C48),
            });
            _s.Disc(new Vector3(13f, 25.5f, 70f), 4.4f, Palette.Hex(0xFFF1D6), 0.3f);
            _s.Stars(26, new Vector3(-2f, 19f, 72f), new Vector2(62f, 16f), 5);

            // Far hills, going back into the last light.
            Color[] far = { Palette.Hex(0x9A5686), Palette.Hex(0x6A427C) };
            for (int row = 0; row < 2; row++)
            {
                for (int i = -4; i <= 4; i++)
                {
                    float h = 10.5f - row * 1.5f + Mathf.Sin(i * 1.9f + row * 2f) * 2.6f;
                    _k.Solid(p, GalioShapes.Finial, new Vector3(i * 10f + row * 5f, h * 0.5f - 6f, 58f - row * 14f), new Vector3(15f, h, 8f), far[row], new Vector3(0, i * 31f, 0), 0.1f - row * 0.05f);
                }
            }

            _s.Mist(new Vector3(0f, 1.5f, 34f), new Vector2(60f, 8f), new Color(0.95f, 0.6f, 0.66f, 0.26f), 2);

            // The hill in three steps: a yard, a terrace, the top the house stands on.
            var earth = Palette.Hex(0x5A4650);
            _k.Prism(p, 20, new Vector3(0f, -0.6f, 6f), new Vector3(46f, 1.2f, 26f), Grass);
            _k.Prism(p, 18, new Vector3(0f, Terrace1 - 0.86f, 7.6f), new Vector3(18.5f, 1.7f, 11f), earth);
            _k.Prism(p, 18, new Vector3(0f, Terrace1 - 0.09f, 7.6f), new Vector3(18.9f, 0.2f, 11.3f), Color.Lerp(Grass, GrassLight, 0.3f));
            _k.Prism(p, 16, new Vector3(-0.6f, Terrace2 - 0.95f, 11.2f), new Vector3(18f, 1.9f, 8.6f), Color.Lerp(earth, StoneDark, 0.3f));
            _k.Prism(p, 16, new Vector3(-0.6f, Terrace2 - 0.09f, 11.2f), new Vector3(18.3f, 0.2f, 8.9f), Color.Lerp(Grass, GrassLight, 0.6f));

            // Rocks and bushes break the terraces' edges.
            var random = new System.Random(9);
            for (int i = 0; i < 22; i++)
            {
                bool upper = i % 2 == 0;
                float a = Mathf.Lerp(-1.35f, 1.35f, (i + 0.5f) / 22f);
                var ring = upper ? new Vector3(Mathf.Sin(a) * 9.2f - 0.6f * 0.5f, Terrace2 - 1.3f, 11.2f - Mathf.Cos(a) * 4.3f) : new Vector3(Mathf.Sin(a) * 9.4f, Terrace1 - 1.25f, 7.6f - Mathf.Cos(a) * 5.55f);
                if (!upper && Mathf.Abs(ring.x) < 2.1f) continue;
                float size = 0.7f + (float)random.NextDouble() * 0.7f;
                _k.Rock(p, random.Next(6), ring, new Vector3(size * 1.3f, size, size), Color.Lerp(StoneDark, Stone, (float)random.NextDouble()), new Vector3(0, (float)random.NextDouble() * 360f, 0));
                if (i % 3 == 0) _k.Solid(p, GalioShapes.Lump, ring + new Vector3(0.5f, 0.9f, -0.1f), new Vector3(1.1f, 0.7f, 0.8f), Color.Lerp(Grass, GrassLight, (float)random.NextDouble()));
            }

            // Steps up either side of the vault, and the path across the yard.
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 6; i++) _k.Solid(p, GalioShapes.Block, new Vector3(side * 2.35f, 0.12f + i * 0.29f, 1.15f + i * 0.34f), new Vector3(1.0f, 0.3f, 0.5f), Color.Lerp(StoneLight, Stone, (i & 1) * 0.6f));
                for (int i = 0; i < 6; i++) _k.Solid(p, GalioShapes.Block, new Vector3(side * 1.5f, Terrace1 + 0.12f + i * 0.3f, 5.7f + i * 0.34f), new Vector3(0.95f, 0.32f, 0.5f), Color.Lerp(StoneLight, Stone, (i & 1) * 0.6f));
            }

            for (int i = 0; i < 26; i++)
            {
                float x = -4f + 8f * (i % 13) / 12f;
                float z = -1.9f - (i / 13) * 0.62f + Mathf.Sin(x * 0.8f) * 0.25f;
                _k.Prism(p, 6, new Vector3(x + (i / 13) * 0.3f, 0.03f, z), new Vector3(0.66f, 0.07f, 0.55f), Color.Lerp(Palette.Hex(0x8D7F86), Palette.Hex(0x74687A), (float)random.NextDouble()), new Vector3(0, i * 41f, 0));
            }

            for (int i = 0; i < 5; i++) _k.Prism(p, 6, new Vector3(Mathf.Sin(i * 2f) * 0.1f, 0.03f, -1.4f + i * 0.62f), new Vector3(0.95f, 0.07f, 0.55f), Color.Lerp(StoneLight, Stone, (i & 1) * 0.5f), new Vector3(0, i * 41f, 0));

            // Firs at the sides, tufts everywhere else.
            Vector4[] firs =
            {
                new Vector4(-9.6f, 0f, 3.5f, 3.4f), new Vector4(-10.6f, 0f, 6.5f, 4.4f), new Vector4(9.7f, 0f, 3.2f, 3.1f), new Vector4(10.8f, 0f, 6.2f, 4.6f),
                new Vector4(6.6f, Terrace2, 11.5f, 3.4f), new Vector4(7.9f, Terrace2 - 0.4f, 12.8f, 4.0f), new Vector4(5.5f, Terrace2, 13.4f, 3.0f), new Vector4(-5.2f, Terrace2, 13.6f, 3.1f), new Vector4(8.6f, Terrace1, 7.5f, 2.6f), new Vector4(-8.9f, Terrace1, 6.6f, 2.4f),
            };
            foreach (var fir in firs) _s.Fir(p, new Vector3(fir.x, fir.y - 0.1f, fir.z), fir.w, Palette.Hex(0x35524E), Palette.Hex(0x5E7A62));
            for (int i = 0; i < 40; i++)
            {
                float x = ((float)random.NextDouble() - 0.5f) * 17f;
                int level = i % 3;
                float z = level == 0 ? -3.6f + (float)random.NextDouble() * 1.2f : level == 1 ? 2.5f + (float)random.NextDouble() * 0.8f : 7.4f + (float)random.NextDouble() * 0.7f;
                if (level > 0 && Mathf.Abs(x) < 3f) continue;
                _s.Tuft(p, new Vector3(x, level == 0 ? 0f : level == 1 ? Terrace1 : Terrace2, z), 0.24f + 0.2f * (float)random.NextDouble(), Color.Lerp(Grass, GrassLight, 0.4f + 0.6f * (float)random.NextDouble()), 3);
            }

            _stage.Fx.Motes(_s.Live, new Vector3(0f, 2.4f, 2f), new Vector3(16f, 4f, 8f), new Color(1f, 0.8f, 0.45f, 0.6f), 6f, 0.09f);
        }

        // ---------- Buildings ----------

        private void Raise(int part, ManorState state)
        {
            if (_parts[part] != null)
            {
                _parts[part].gameObject.SetActive(false);
                UnityEngine.Object.Destroy(_parts[part].gameObject);
            }

            var root = _k.Pivot(_stage.Root, "Part " + part, Spots[part]);
            var still = _k.Pivot(root, "Still", Vector3.zero);
            var live = _k.Pivot(root, "Live", Vector3.zero);
            _parts[part] = root;
            _pop[part] = 0f;
            if (part == Tree) OldTree(still, state.Legacy);
            else
            {
                int level = state.Levels[part];
                switch ((BuildingId)part)
                {
                    case BuildingId.Barracks: Barracks(still, live, state.Classes); break;
                    case BuildingId.Forge: Forge(still, live, level); break;
                    case BuildingId.Infirmary: Infirmary(still, live, level); break;
                    case BuildingId.Apothecary: Apothecary(still, live, level); break;
                    case BuildingId.TrainingYard: Yard(still, live, level); break;
                    case BuildingId.Nursery: House(still, live, level); break;
                    case BuildingId.FamilyVault: Vault(still, live, level); break;
                    default: MapRoom(still, live, level); break;
                }
            }

            _stage.Bake(still);
            _stage.Adopt(root);
        }

        /// <summary>Ground that is staked out and waiting: four posts, a rope, a stack of planks.</summary>
        private void Plot(Transform p, float width, float depth)
        {
            _k.Box(p, new Vector3(0, 0.03f, 0), new Vector3(width, 0.06f, depth), Palette.Hex(0x6B5550));
            for (int x = -1; x <= 1; x += 2)
            {
                for (int z = -1; z <= 1; z += 2)
                {
                    _k.Box(p, new Vector3(x * width * 0.5f, 0.32f, z * depth * 0.5f), new Vector3(0.1f, 0.68f, 0.1f), StageKit.WoodLight, new Vector3(z * 4f, 0, x * 5f));
                }

                _k.Box(p, new Vector3(x * width * 0.5f, 0.5f, 0), new Vector3(0.035f, 0.035f, depth), StageKit.Cloth);
                _k.Box(p, new Vector3(0, 0.5f, x * depth * 0.5f), new Vector3(width, 0.035f, 0.035f), StageKit.Cloth);
            }

            for (int i = 0; i < 5; i++) _k.Box(p, new Vector3(-width * 0.12f + (i % 3) * 0.2f + (i / 3) * 0.1f, 0.12f + (i / 3) * 0.13f, 0.05f), new Vector3(0.18f, 0.12f, depth * 0.55f), Color.Lerp(StageKit.Wood, StageKit.WoodLight, (i % 2) * 0.8f), new Vector3(0, 12f, 0));
            _k.Solid(p, GalioShapes.Block, new Vector3(width * 0.28f, 0.17f, -depth * 0.12f), new Vector3(0.4f, 0.26f, 0.34f), StoneLight, new Vector3(0, 20f, 0));
            _k.Solid(p, GalioShapes.Block, new Vector3(width * 0.2f, 0.17f, depth * 0.2f), new Vector3(0.4f, 0.26f, 0.34f), Stone, new Vector3(0, -14f, 0));
        }

        /// <summary>A gabled roof over a box <paramref name="w"/> wide and <paramref name="d"/> deep, its foot at <paramref name="at"/>; the gable faces the viewer unless <paramref name="eaves"/>.</summary>
        private void Roof(Transform parent, Vector3 at, float w, float h, float d, Color color, bool eaves = false, Color? gable = null)
        {
            var p = _k.Pivot(parent, "Roof", at, new Vector3(0, eaves ? 90f : 0f, 0));
            if (eaves) (w, d) = (d, w);
            _k.Solid(p, WorldMeshes.Wedge, Vector3.zero, new Vector3(w, h, d * 0.94f), gable ?? PlasterDark);
            float slope = Mathf.Sqrt(w * w * 0.25f + h * h);
            float angle = Mathf.Atan2(h, w * 0.5f) * Mathf.Rad2Deg;
            for (int side = -1; side <= 1; side += 2)
            {
                for (int row = 0; row < 4; row++)
                {
                    float t = (row + 0.36f) / 4f;
                    var on = new Vector3(side * w * 0.5f * (1f - t), h * t, 0f) + new Vector3(side * Mathf.Sin(angle * Mathf.Deg2Rad), Mathf.Cos(angle * Mathf.Deg2Rad), 0f) * (0.05f - row * 0.004f);
                    _k.Box(p, on, new Vector3(slope * 0.31f, 0.07f, d * 1.12f), Color.Lerp(color, Color.white, row * 0.05f + (side > 0 ? 0f : 0.05f)), new Vector3(0, 0, -side * (angle - 5f)));
                }
            }

            _k.Box(p, new Vector3(0, h + 0.05f, 0), new Vector3(0.14f, 0.12f, d * 1.16f), Color.Lerp(color, Color.black, 0.25f));
        }

        private void Window(Transform p, Vector3 at, float w, float h, Color? light, bool round = false)
        {
            if (round)
            {
                _k.Can(p, at, new Vector3(w * 1.24f, 0.05f, w * 1.24f), StageKit.WoodDark, new Vector3(90f, 0, 0));
                _k.Can(p, at + new Vector3(0, 0, -0.03f), new Vector3(w, 0.05f, w), light ?? Palette.Hex(0x2A2340), new Vector3(90f, 0, 0), light.HasValue ? 0.85f : 0f);
            }
            else
            {
                _k.Box(p, at, new Vector3(w * 1.3f, h * 1.22f, 0.08f), StageKit.WoodDark);
                _k.Box(p, at + new Vector3(0, 0, -0.03f), new Vector3(w, h, 0.07f), light ?? Palette.Hex(0x2A2340), default, light.HasValue ? 0.85f : 0f);
            }

            _k.Box(p, at + new Vector3(0, 0, -0.075f), new Vector3(0.04f, h, 0.03f), StageKit.WoodDark);
            _k.Box(p, at + new Vector3(0, 0, -0.075f), new Vector3(w, 0.04f, 0.03f), StageKit.WoodDark);
            if (light.HasValue) _k.Shine(p, MeshFactory.Quad, at + new Vector3(0, 0, -0.2f), new Vector3(w * 3.2f, h * 2.8f, 1f), light.Value.WithAlpha(0.22f));
        }

        private void Door(Transform p, Vector3 foot, float w, float h, Color color)
        {
            _k.Box(p, foot + Vector3.up * h * 0.52f, new Vector3(w * 1.26f, h * 1.08f, 0.09f), StageKit.WoodDark);
            _k.Box(p, foot + new Vector3(0, h * 0.5f, -0.04f), new Vector3(w, h, 0.08f), color);
            _k.Box(p, foot + new Vector3(0, h * 0.78f, -0.09f), new Vector3(w * 0.9f, 0.05f, 0.02f), StageKit.Iron);
            _k.Box(p, foot + new Vector3(0, h * 0.26f, -0.09f), new Vector3(w * 0.9f, 0.05f, 0.02f), StageKit.Iron);
            _k.Ball(p, foot + new Vector3(w * 0.32f, h * 0.5f, -0.11f), Vector3.one * 0.07f, Gold, default, 0.3f);
        }

        /// <summary>Plaster between dark beams on a stone foot: the walls of every house here.</summary>
        private void Walls(Transform p, Vector3 foot, Vector3 size, Color plaster)
        {
            _k.Box(p, foot + Vector3.up * size.y * 0.5f, size, plaster);
            _k.Box(p, foot + Vector3.up * 0.13f, new Vector3(size.x + 0.12f, 0.3f, size.z + 0.12f), Stone);
            for (int side = -1; side <= 1; side += 2)
            {
                _k.Box(p, foot + new Vector3(side * size.x * 0.5f, size.y * 0.5f, -size.z * 0.5f), new Vector3(0.12f, size.y, 0.12f), StageKit.WoodDark);
                _k.Box(p, foot + new Vector3(side * size.x * 0.5f, size.y * 0.5f, size.z * 0.5f), new Vector3(0.12f, size.y, 0.12f), StageKit.WoodDark);
                _k.Box(p, foot + new Vector3(side * (size.x * 0.5f), size.y - 0.05f, 0), new Vector3(0.13f, 0.12f, size.z), StageKit.WoodDark);
            }

            _k.Box(p, foot + new Vector3(0, size.y - 0.05f, -size.z * 0.5f), new Vector3(size.x, 0.12f, 0.12f), StageKit.WoodDark);
        }

        private void Chimney(Transform p, Transform live, Vector3 foot, float height, float width, bool smoke, Color tone, float rate = 5f)
        {
            _k.Box(p, foot + Vector3.up * height * 0.5f, new Vector3(width, height, width), Stone);
            for (int i = 0; i < 3; i++) _k.Solid(p, GalioShapes.Block, foot + new Vector3((i % 2 - 0.5f) * width * 0.3f, height * (0.25f + i * 0.26f), -width * 0.5f), new Vector3(width * 0.6f, width * 0.34f, 0.08f), StoneLight);
            _k.Solid(p, GalioShapes.Block, foot + Vector3.up * height, new Vector3(width * 1.3f, width * 0.34f, width * 1.3f), StoneDark);
            if (smoke) _stage.Fx.Smoke(live, foot + Vector3.up * (height + 0.15f), tone, width * 0.25f, rate, width * 1.1f);
        }

        /// <summary>Something that burns: baked core, live tongues, and one real lamp when asked.</summary>
        private void Fire(Transform live, Vector3 at, float size, Color color, float range = 0f, float intensity = 0f)
        {
            Light light = range > 0f ? _k.Lamp(live, at + new Vector3(0, size, -size), color, range, intensity) : null;
            var a = _k.Flame(live, at, new Vector3(size * 0.7f, size * 1.2f, size * 0.7f), color);
            var b = _k.Flame(live, at + new Vector3(0, 0.02f, -size * 0.15f), new Vector3(size * 0.4f, size * 0.75f, size * 0.4f), Color.Lerp(color, Palette.Hex(0xFFF0B0), 0.7f));
            _stage.Moves.Fire(a, light, 0.22f, at.x * 3f);
            _stage.Moves.Fire(b, null, 0.3f, at.x * 5f + 3f);
        }

        private void Lamp(Transform p, Vector3 at, float size, Color light)
        {
            _k.Prism(p, 6, at, new Vector3(size * 0.55f, size * 0.7f, size * 0.55f), light, default, 0.9f);
            _k.Cone(p, at + Vector3.up * size * 0.5f, new Vector3(size * 0.8f, size * 0.36f, size * 0.8f), Palette.GalioIron);
            _k.Box(p, at - Vector3.up * size * 0.4f, new Vector3(size * 0.6f, size * 0.12f, size * 0.6f), Palette.GalioIron);
            _k.Shine(p, MeshFactory.Quad, at + new Vector3(0, 0, -size * 0.5f), Vector3.one * size * 4.6f, light.WithAlpha(0.42f));
        }

        private void Banner(Transform live, Vector3 top, float size, Color color, float phase)
        {
            var hinge = _k.Pivot(live, "Banner", top);
            _k.LiveSolid(hinge, WorldMeshes.Pennant, Vector3.zero, new Vector3(size, size * 0.9f, 1f), color);
            _stage.Moves.Sway(hinge, Vector3.up, 14f, 1.1f + phase * 0.07f, phase);
        }

        // ---------- One building each ----------

        private void Barracks(Transform p, Transform live, bool[] classes)
        {
            int open = 0;
            foreach (bool c in classes) if (c) open++;
            float w = 2.7f + open * 0.12f;
            Walls(p, new Vector3(0, 0, 0.5f), new Vector3(w, 1.15f, 1.5f), PlasterDark);
            Roof(p, new Vector3(0, 1.13f, 0.5f), w + 0.25f, 0.95f, 1.75f, Palette.Hex(0x8A3F4C), true);
            Door(p, new Vector3(0, 0, -0.28f), 0.5f, 0.82f, StageKit.Wood);
            Window(p, new Vector3(-0.9f, 0.66f, -0.27f), 0.36f, 0.36f, Lit);
            Window(p, new Vector3(0.9f, 0.66f, -0.27f), 0.36f, 0.36f, open > 1 ? Lit : (Color?)null);
            // Crossed blades over the door.
            for (int side = -1; side <= 1; side += 2) _k.Box(p, new Vector3(0, 1.32f, -0.55f), new Vector3(0.07f, 0.72f, 0.04f), Palette.Hex(0xD6D8E6), new Vector3(0, 0, side * 42f));
            _k.Can(p, new Vector3(0, 1.32f, -0.52f), new Vector3(0.44f, 0.04f, 0.44f), StageKit.WoodDark, new Vector3(90f, 0, 0));
            // One pole a class, five in all: bare until the class comes home.
            for (int i = 0; i < classes.Length; i++)
            {
                float x = (i - 2) * 0.78f;
                float high = 1.95f + (i % 2) * 0.12f;
                _k.Can(p, new Vector3(x, high * 0.5f, -1.0f), new Vector3(0.07f, high * 0.5f, 0.07f), StageKit.WoodDark);
                _k.Ball(p, new Vector3(x, high + 0.03f, -1.0f), Vector3.one * 0.12f, classes[i] ? Gold : StageKit.Iron, default, classes[i] ? 0.25f : 0f);
                _k.Box(p, new Vector3(x, high - 0.12f, -1.04f), new Vector3(0.58f, 0.05f, 0.05f), StageKit.WoodDark);
                if (classes[i]) Banner(live, new Vector3(x, high - 0.13f, -1.08f), 0.54f, StageKit.ClassColor((HeroClassId)i), i);
            }

            if (open >= 3) _s.Barrel(p, new Vector3(1.85f, 0, -0.35f), 0.55f);
            if (open >= 4) _s.Crate(p, new Vector3(-1.85f, 0, -0.35f), 0.48f, 14f);
        }

        private void Forge(Transform p, Transform live, int level)
        {
            if (level <= 0)
            {
                Plot(p, 2.9f, 1.9f);
                return;
            }

            var roof = Color.Lerp(Palette.Hex(0x5A4B66), Palette.Hex(0x6C4650), 0.5f);
            float w = 2.5f + Mathf.Min(level, 6) * 0.1f;
            // The hearth: brick, a hood, and the fire everything else is for.
            _k.Box(p, new Vector3(-0.55f, 0.36f, 0.55f), new Vector3(1.1f, 0.72f, 0.9f), Palette.Hex(0x7A4A48));
            _k.Box(p, new Vector3(-0.55f, 0.42f, 0.08f), new Vector3(0.66f, 0.42f, 0.1f), Palette.Hex(0x1C1020));
            _k.Box(p, new Vector3(-0.55f, 0.3f, 0.04f), new Vector3(0.58f, 0.16f, 0.1f), Palette.Ember, default, 0.9f);
            _k.Shine(p, MeshFactory.Quad, new Vector3(-0.55f, 0.5f, -0.3f), Vector3.one * (2.2f + level * 0.12f), Palette.Flame.WithAlpha(0.34f));
            Fire(live, new Vector3(-0.55f, 0.34f, -0.02f), 0.42f + level * 0.02f, Palette.Flame, 4.5f, 1.1f + level * 0.07f);
            // The anvil on its stump.
            _k.Can(p, new Vector3(0.55f, 0.18f, -0.55f), new Vector3(0.46f, 0.18f, 0.46f), StageKit.Wood);
            _k.Box(p, new Vector3(0.55f, 0.42f, -0.55f), new Vector3(0.26f, 0.14f, 0.2f), StageKit.Iron);
            _k.Box(p, new Vector3(0.55f, 0.55f, -0.55f), new Vector3(0.68f, 0.14f, 0.28f), Palette.Hex(0x8E889E));
            _k.Cone(p, new Vector3(0.98f, 0.55f, -0.55f), new Vector3(0.16f, 0.26f, 0.2f), Palette.Hex(0x8E889E), new Vector3(0, 0, -90f));
            _k.Box(p, new Vector3(0.48f, 0.65f, -0.55f), new Vector3(0.4f, 0.05f, 0.08f), Palette.Ember, new Vector3(0, 18f, 0), 0.85f);

            // Posts and a roof over it, then walls behind, then a second bay.
            for (int side = -1; side <= 1; side += 2)
            {
                _k.Box(p, new Vector3(side * w * 0.5f, 0.78f, -0.85f), new Vector3(0.14f, 1.56f, 0.14f), StageKit.WoodDark);
                _k.Box(p, new Vector3(side * w * 0.5f, 0.78f, 0.95f), new Vector3(0.14f, 1.56f, 0.14f), StageKit.WoodDark);
                _k.Box(p, new Vector3(side * (w * 0.5f - 0.2f), 1.36f, -0.85f), new Vector3(0.09f, 0.5f, 0.09f), StageKit.WoodDark, new Vector3(0, 0, side * -45f));
            }

            _k.Box(p, new Vector3(0, 1.56f, -0.85f), new Vector3(w + 0.2f, 0.13f, 0.13f), StageKit.WoodDark);
            Roof(p, new Vector3(0, 1.58f, 0.05f), w + 0.3f, 0.75f, 2.0f, roof, true);
            if (level >= 2) Chimney(p, live, new Vector3(-0.55f, 0.7f, 0.7f), level >= 7 ? 2.7f : 2.15f, level >= 7 ? 0.56f : 0.46f, true, new Color(0.62f, 0.55f, 0.66f, 0.5f), 4f + level * 0.6f);
            if (level >= 3)
            {
                _k.Box(p, new Vector3(0, 0.78f, 1.0f), new Vector3(w, 1.56f, 0.12f), level >= 5 ? StoneDark : StageKit.Wood);
                // Blades on the wall, one more with every step from here.
                for (int i = 0; i < Mathf.Min(level - 2, 5); i++)
                {
                    float x = 0.22f + i * 0.21f;
                    _k.Box(p, new Vector3(x, 1.08f, 0.9f), new Vector3(0.07f, 0.56f, 0.03f), Palette.Hex(0xC8CCE0));
                    _k.Box(p, new Vector3(x, 0.78f, 0.89f), new Vector3(0.19f, 0.05f, 0.05f), Gold);
                }
            }

            if (level >= 4)
            {
                _k.Box(p, new Vector3(-1.02f, 0.2f, -0.75f), new Vector3(0.8f, 0.4f, 0.44f), StageKit.Wood);
                _k.Box(p, new Vector3(-1.02f, 0.39f, -0.75f), new Vector3(0.66f, 0.05f, 0.3f), Palette.Hex(0x6FB8D8), default, 0.3f);
                _s.Barrel(p, new Vector3(1.55f, 0, -0.3f), 0.52f);
            }

            if (level >= 5)
            {
                for (int side = -1; side <= 1; side += 2) _k.Box(p, new Vector3(side * w * 0.5f, 0.5f, 0.35f), new Vector3(0.16f, 1.0f, 1.2f), Stone);
            }

            if (level >= 6)
            {
                // The sign: a hammer on a board, hung from the eave.
                var sign = _k.Pivot(live, "Sign", new Vector3(0.75f, 1.5f, -1.05f));
                _k.LiveSolid(sign, GalioShapes.Block, new Vector3(0, -0.36f, 0), new Vector3(0.64f, 0.56f, 0.06f), StageKit.Wood);
                _k.LiveSolid(sign, GalioShapes.Block, new Vector3(0, -0.42f, -0.05f), new Vector3(0.07f, 0.36f, 0.04f), StageKit.Cloth);
                _k.LiveSolid(sign, GalioShapes.Block, new Vector3(0, -0.24f, -0.05f), new Vector3(0.34f, 0.15f, 0.06f), Gold, default, 0.2f);
                _stage.Moves.Sway(sign, Vector3.forward, 5f, 1.4f, 0.6f);
            }

            if (level >= 7) _stage.Fx.Embers(live, new Vector3(-0.55f, 3.5f, 0.7f), new Vector3(0.3f, 0.2f, 0.3f), Palette.Flame, 5f);
            if (level >= 8) Crowned(p, live, new Vector3(0, 2.36f, 0.05f), w * 0.5f + 0.1f, Palette.Hex(0xE07038));
        }

        /// <summary>A finished building: gilded finials at both ends of the ridge and a pennant between.</summary>
        private void Crowned(Transform p, Transform live, Vector3 ridge, float half, Color flag)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                _k.Can(p, ridge + new Vector3(side * half, 0.14f, 0), new Vector3(0.07f, 0.14f, 0.07f), Gold, default, 0.2f);
                _k.Ball(p, ridge + new Vector3(side * half, 0.33f, 0), Vector3.one * 0.2f, Gold, default, 0.35f);
            }

            _k.Can(p, ridge + new Vector3(0, 0.42f, 0), new Vector3(0.06f, 0.42f, 0.06f), StageKit.WoodDark);
            _k.Ball(p, ridge + new Vector3(0, 0.88f, 0), Vector3.one * 0.13f, Gold, default, 0.35f);
            var hinge = _k.Pivot(live, "Flag", ridge + new Vector3(0, 0.8f, 0));
            _k.LiveSolid(hinge, WorldMeshes.Pennant, Vector3.zero, new Vector3(0.36f, 0.42f, 1f), flag, new Vector3(0, 0, 90f));
            _stage.Moves.Sway(hinge, Vector3.up, 22f, 1.7f, ridge.x);
        }

        private void Infirmary(Transform p, Transform live, int level)
        {
            if (level <= 0)
            {
                Plot(p, 2.7f, 1.8f);
                return;
            }

            var green = Palette.Hex(0x7BE0B0);
            var tiles = Palette.Hex(0x3F7F78);
            if (level == 1)
            {
                // A field tent: white cloth, a cot inside, the lantern already lit.
                _k.Solid(p, WorldMeshes.Wedge, new Vector3(0, 0, 0.4f), new Vector3(2.1f, 1.7f, 1.9f), StageKit.Cloth);
                _k.Solid(p, WorldMeshes.Wedge, new Vector3(0, 0.01f, -0.5f), new Vector3(1.0f, 1.25f, 0.14f), Palette.Hex(0x3A2C40));
                _k.Shine(p, MeshFactory.Quad, new Vector3(0, 0.45f, -0.62f), new Vector3(1.2f, 1.2f, 1f), Lit.WithAlpha(0.4f));
                Heart(p, new Vector3(0, 1.45f, -0.66f), 0.3f);
            }
            else
            {
                bool wing = level >= 5;
                Walls(p, new Vector3(-0.2f, 0, 0.45f), new Vector3(2.2f, 1.25f, 1.5f), Plaster);
                Roof(p, new Vector3(-0.2f, 1.23f, 0.45f), 2.5f, 1.15f, 1.7f, tiles, false, Plaster);
                Door(p, new Vector3(-0.2f, 0, -0.33f), 0.5f, 0.85f, Palette.Hex(0x3F7F78));
                Window(p, new Vector3(-0.92f, 0.72f, -0.32f), 0.36f, 0.4f, Lit);
                Window(p, new Vector3(0.52f, 0.72f, -0.32f), 0.36f, 0.4f, level >= 4 ? Lit : (Color?)null);
                Heart(p, new Vector3(-0.2f, 1.72f, -0.42f), level >= 6 ? 0.42f : 0.34f);
                if (level >= 4) Chimney(p, live, new Vector3(0.55f, 1.3f, 0.75f), 1.25f, 0.32f, true, new Color(0.8f, 0.86f, 0.9f, 0.34f), 3f);
                if (wing)
                {
                    Walls(p, new Vector3(1.4f, 0, 0.55f), new Vector3(1.1f, 0.95f, 1.2f), Plaster);
                    Roof(p, new Vector3(1.4f, 0.93f, 0.55f), 1.35f, 0.6f, 1.4f, tiles, true);
                    Window(p, new Vector3(1.4f, 0.55f, -0.06f), 0.42f, 0.32f, Lit);
                }

                if (level >= 7)
                {
                    // A bell turret on the ridge.
                    _k.Box(p, new Vector3(-0.2f, 2.5f, 0.45f), new Vector3(0.5f, 0.5f, 0.5f), Plaster);
                    _k.Box(p, new Vector3(-0.2f, 2.52f, 0.18f), new Vector3(0.3f, 0.32f, 0.06f), Palette.Hex(0x2A2340));
                    _k.Ball(p, new Vector3(-0.2f, 2.5f, 0.14f), new Vector3(0.2f, 0.22f, 0.12f), Gold, default, 0.35f);
                    _k.Solid(p, GalioShapes.Finial, new Vector3(-0.2f, 3.0f, 0.45f), new Vector3(0.86f, 0.6f, 0.86f), tiles, new Vector3(0, 45f, 0));
                }
            }

            // The lantern on its post, then a second; the herb beds.
            for (int side = -1; side <= (level >= 6 ? 1 : -1); side += 2)
            {
                float x = side * 1.45f - 0.05f;
                _k.Can(p, new Vector3(x, 0.7f, -0.95f), new Vector3(0.08f, 0.7f, 0.08f), StageKit.WoodDark);
                _k.Box(p, new Vector3(x - side * 0.14f, 1.4f, -0.95f), new Vector3(0.4f, 0.06f, 0.06f), StageKit.WoodDark);
                Lamp(p, new Vector3(x - side * 0.28f, 1.12f, -0.95f), 0.36f, green);
            }

            if (level >= 3)
            {
                for (int bed = 0; bed < (level >= 5 ? 2 : 1); bed++)
                {
                    var at = new Vector3(0.62f + bed * 0.95f, 0, -0.95f);
                    _k.Box(p, at + Vector3.up * 0.09f, new Vector3(0.82f, 0.18f, 0.44f), StageKit.Wood);
                    for (int i = 0; i < 4; i++)
                    {
                        _s.Tuft(p, at + new Vector3(-0.28f + i * 0.19f, 0.16f, 0), 0.26f, i % 2 == 0 ? Palette.Hex(0x7FC47A) : Palette.Hex(0x5CA878), 3);
                        _k.Ball(p, at + new Vector3(-0.28f + i * 0.19f, 0.42f, -0.05f), Vector3.one * 0.09f, i % 2 == 0 ? Palette.Hex(0xF3A6C0) : Palette.Hex(0xF5E08A), default, 0.2f);
                    }
                }
            }

            if (level >= 8) Crowned(p, live, new Vector3(1.4f, 1.55f, 0.55f), 0.6f, green);
        }

        private void Heart(Transform p, Vector3 at, float size)
        {
            var red = Palette.Hex(0xE8506A);
            for (int side = -1; side <= 1; side += 2) _k.Can(p, at + new Vector3(side * size * 0.24f, size * 0.12f, 0), new Vector3(size * 0.56f, 0.04f, size * 0.56f), red, new Vector3(90f, 0, 0), 0.25f);
            _k.Box(p, at + new Vector3(0, -size * 0.1f, 0), new Vector3(size * 0.56f, size * 0.56f, 0.08f), red, new Vector3(0, 0, 45f), 0.25f);
        }

        private void Apothecary(Transform p, Transform live, int level)
        {
            if (level <= 0)
            {
                Plot(p, 1.7f, 1.5f);
                return;
            }

            var violet = Palette.Hex(0xA66BFF);
            var roof = Palette.Hex(0x6E468E);
            var brew = Palette.Hex(0xC78BFF);
            // The kettle outside is the first thing bought and never leaves.
            _k.Ball(p, new Vector3(-0.62f, 0.36f, -0.85f), new Vector3(0.62f, 0.54f, 0.62f), Palette.Hex(0x3A3348));
            _k.Can(p, new Vector3(-0.62f, 0.56f, -0.85f), new Vector3(0.5f, 0.04f, 0.5f), brew, default, 0.8f);
            _k.Ring(p, new Vector3(-0.62f, 0.58f, -0.85f), new Vector3(0.58f, 0.3f, 0.58f), Palette.Hex(0x5A5268));
            _k.Shine(p, MeshFactory.Quad, new Vector3(-0.62f, 0.75f, -1.1f), Vector3.one * 1.5f, brew.WithAlpha(0.4f));
            _stage.Fx.Bubbles(live, new Vector3(-0.62f, 0.62f, -0.85f), brew, 0.18f, 4f, 0.09f);
            if (level == 1)
            {
                // Four poles and an awning.
                for (int side = -1; side <= 1; side += 2)
                {
                    _k.Box(p, new Vector3(side * 0.7f, 0.7f, -0.35f), new Vector3(0.1f, 1.4f, 0.1f), StageKit.WoodDark);
                    _k.Box(p, new Vector3(side * 0.7f, 0.85f, 0.6f), new Vector3(0.1f, 1.7f, 0.1f), StageKit.WoodDark);
                }

                _k.Box(p, new Vector3(0, 1.56f, 0.12f), new Vector3(1.8f, 0.08f, 1.4f), roof, new Vector3(-16f, 0, 0));
                _k.Box(p, new Vector3(0, 0.5f, 0.35f), new Vector3(1.2f, 0.1f, 0.4f), StageKit.Wood);
                Bottles(p, new Vector3(0, 0.55f, 0.3f), 4);
                return;
            }

            float high = level == 2 ? 1.9f : 2.35f;
            _k.Prism(p, 10, new Vector3(0, high * 0.5f, 0.35f), new Vector3(1.5f, high, 1.5f), Plaster);
            _k.Prism(p, 10, new Vector3(0, 0.16f, 0.35f), new Vector3(1.66f, 0.34f, 1.66f), Stone);
            _k.Prism(p, 10, new Vector3(0, high - 0.04f, 0.35f), new Vector3(1.66f, 0.14f, 1.66f), StageKit.WoodDark);
            Door(p, new Vector3(0.12f, 0, -0.42f), 0.44f, 0.8f, roof);
            Window(p, new Vector3(0.05f, high - 0.55f, -0.41f), 0.44f, 0.44f, brew, true);
            if (level >= 3)
            {
                _k.Box(p, new Vector3(0.95f, 0.75f, -0.1f), new Vector3(0.7f, 0.08f, 0.36f), StageKit.Wood);
                _k.Box(p, new Vector3(0.95f, 0.35f, -0.1f), new Vector3(0.7f, 0.08f, 0.36f), StageKit.Wood);
                for (int side = -1; side <= 1; side += 2) _k.Box(p, new Vector3(0.95f + side * 0.35f, 0.5f, -0.1f), new Vector3(0.07f, 1.0f, 0.34f), StageKit.WoodDark);
                Bottles(p, new Vector3(0.95f, 0.79f, -0.15f), 3);
                Bottles(p, new Vector3(0.95f, 0.39f, -0.15f), 3);
            }

            if (level < 4)
            {
                _k.Cone(p, new Vector3(0, high + 0.62f, 0.35f), new Vector3(2.0f, 1.3f, 2.0f), roof);
                _k.Cone(p, new Vector3(0, high + 0.95f, 0.35f), new Vector3(1.24f, 0.86f, 1.24f), Color.Lerp(roof, Color.white, 0.12f));
                _k.Ball(p, new Vector3(0, high + 1.36f, 0.35f), Vector3.one * 0.18f, Gold, default, 0.3f);
                return;
            }

            // The last step takes the roof off and puts a great glass still there.
            _k.Can(p, new Vector3(0, high + 0.12f, 0.35f), new Vector3(1.3f, 0.1f, 1.3f), Gold, default, 0.15f);
            _k.Ball(p, new Vector3(0, high + 0.72f, 0.35f), new Vector3(1.24f, 1.2f, 1.24f), Palette.Hex(0x7A42C8), default, 0.5f);
            _k.Ball(p, new Vector3(-0.2f, high + 1.0f, -0.12f), new Vector3(0.3f, 0.24f, 0.12f), Palette.Hex(0xF6E8FF), new Vector3(0, 0, 30f), 0.9f);
            _k.Can(p, new Vector3(0, high + 1.42f, 0.35f), new Vector3(0.32f, 0.22f, 0.32f), Gold, default, 0.15f);
            _k.Shine(p, MeshFactory.Quad, new Vector3(0, high + 0.75f, -0.5f), Vector3.one * 3.0f, violet.WithAlpha(0.22f));
            for (int i = 0; i < 5; i++)
            {
                float a = -0.4f + i * 0.5f;
                _k.Can(p, new Vector3(0.1f + Mathf.Sin(a) * 0.75f, high + 1.6f - i * 0.42f, 0.2f), new Vector3(0.12f, 0.24f, 0.12f), Palette.Hex(0xC07A4A), new Vector3(0, 0, 18f - i * 8f));
            }

            _stage.Fx.Bubbles(live, new Vector3(0, high + 1.7f, 0.35f), brew, 0.1f, 5f, 0.13f);
        }

        private void Bottles(Transform p, Vector3 at, int count)
        {
            Color[] glass = { Palette.Hex(0xE8506A), Palette.Hex(0x58C8F0), Palette.Hex(0x7BE08A), Palette.Hex(0xF5C04A) };
            for (int i = 0; i < count; i++)
            {
                var foot = at + new Vector3((i - (count - 1) * 0.5f) * 0.2f, 0.09f, 0);
                _k.Ball(p, foot, new Vector3(0.16f, 0.18f, 0.16f), glass[(i + count) % 4], default, 0.55f);
                _k.Can(p, foot + Vector3.up * 0.12f, new Vector3(0.06f, 0.05f, 0.06f), StageKit.Cloth);
            }
        }

        private void Yard(Transform p, Transform live, int level)
        {
            if (level <= 0)
            {
                Plot(p, 3.0f, 2.0f);
                return;
            }

            _k.Prism(p, 14, new Vector3(0, 0.04f, 0), new Vector3(3.7f, 0.1f, 2.7f), level >= 3 ? StoneLight : Palette.Hex(0xB59A7C));
            _k.Prism(p, 14, new Vector3(0, 0.07f, 0), new Vector3(3.2f, 0.1f, 2.25f), level >= 3 ? Palette.Hex(0xC8AE8C) : Palette.Hex(0xA68A70));
            // A rail round the back.
            for (int i = 0; i <= 6; i++)
            {
                float a = Mathf.Lerp(200f, -20f, i / 6f) * Mathf.Deg2Rad;
                var at = new Vector3(Mathf.Cos(a) * 1.8f, 0.34f, Mathf.Sin(a) * 1.25f);
                _k.Box(p, at, new Vector3(0.11f, 0.7f, 0.11f), StageKit.WoodDark);
                if (i == 6) break;
                float b = Mathf.Lerp(200f, -20f, (i + 1) / 6f) * Mathf.Deg2Rad;
                var to = new Vector3(Mathf.Cos(b) * 1.8f, 0.34f, Mathf.Sin(b) * 1.25f);
                var mid = (at + to) * 0.5f;
                float turn = -Mathf.Atan2(to.z - at.z, to.x - at.x) * Mathf.Rad2Deg;
                for (int r = 0; r < 2; r++) _k.Box(p, mid + Vector3.up * (0.2f - r * 0.26f), new Vector3((to - at).magnitude, 0.07f, 0.06f), StageKit.Wood, new Vector3(0, turn, 0));
            }

            Dummy(p, new Vector3(-0.85f, 0.1f, 0.1f), 1f);
            if (level >= 2)
            {
                Dummy(p, new Vector3(0.1f, 0.1f, 0.5f), 0.92f);
                // A round target on a trestle.
                var butt = new Vector3(1.05f, 0.78f, 0.15f);
                Color[] rings = { StageKit.Cloth, Palette.Hex(0xD8485E), StageKit.Cloth, Palette.Hex(0xD8485E) };
                for (int i = 0; i < 4; i++) _k.Can(p, butt + new Vector3(0, 0, -0.03f * i), new Vector3(0.84f - i * 0.21f, 0.04f, 0.84f - i * 0.21f), rings[i], new Vector3(80f, 0, 0));
                for (int side = -1; side <= 1; side += 2) _k.Box(p, new Vector3(1.05f + side * 0.24f, 0.42f, 0.24f), new Vector3(0.09f, 0.86f, 0.09f), StageKit.WoodDark, new Vector3(0, 0, side * 14f));
                _k.Box(p, butt + new Vector3(0.06f, 0.05f, -0.32f), new Vector3(0.03f, 0.03f, 0.5f), StageKit.WoodLight, new Vector3(6f, 4f, 0));
                // Practice blades in a rack.
                _k.Box(p, new Vector3(-0.1f, 0.3f, -0.72f), new Vector3(0.9f, 0.08f, 0.1f), StageKit.Wood);
                for (int i = 0; i < 4; i++) _k.Box(p, new Vector3(-0.42f + i * 0.21f, 0.46f, -0.74f), new Vector3(0.07f, 0.62f, 0.05f), i % 2 == 0 ? Palette.Hex(0xC8CCE0) : StageKit.WoodLight, new Vector3(-10f, 0, 0));
            }

            if (level < 3) return;
            // The swinging log that teaches when to step aside.
            for (int side = -1; side <= 1; side += 2) _k.Box(p, new Vector3(side * 0.62f, 1.05f, 0.95f), new Vector3(0.13f, 2.1f, 0.13f), StageKit.WoodDark, new Vector3(0, 0, side * 5f));
            _k.Box(p, new Vector3(0, 2.05f, 0.95f), new Vector3(1.5f, 0.14f, 0.16f), StageKit.WoodDark);
            var swing = _k.Pivot(live, "Log", new Vector3(0, 2.0f, 0.9f));
            _k.LiveSolid(swing, GalioShapes.Block, new Vector3(0, -0.45f, 0), new Vector3(0.05f, 0.9f, 0.05f), StageKit.Cloth);
            _k.LiveSolid(swing, MeshFactory.Primitive(PrimitiveType.Cylinder), new Vector3(0, -0.95f, 0), new Vector3(0.36f, 0.24f, 0.36f), StageKit.Wood, new Vector3(0, 0, 90f));
            _stage.Moves.Sway(swing, Vector3.forward, 30f, 2.1f, 0f);
            for (int side = -1; side <= 1; side += 2)
            {
                _k.Can(p, new Vector3(side * 1.7f, 0.5f, -0.75f), new Vector3(0.1f, 0.5f, 0.1f), StageKit.WoodDark);
                _k.Cone(p, new Vector3(side * 1.7f, 1.04f, -0.75f), new Vector3(0.34f, 0.24f, 0.34f), StageKit.Iron, new Vector3(180f, 0, 0));
                Fire(live, new Vector3(side * 1.7f, 1.1f, -0.75f), 0.34f, Palette.Flame);
                _k.Shine(p, MeshFactory.Quad, new Vector3(side * 1.7f, 1.3f, -0.95f), Vector3.one * 1.7f, Palette.Flame.WithAlpha(0.36f));
            }

            Banner(live, new Vector3(0, 1.98f, 0.8f), 0.42f, Gold, 2f);
        }

        private void Dummy(Transform p, Vector3 at, float size)
        {
            var straw = Palette.Hex(0xE0BE7A);
            _k.Can(p, at + Vector3.up * 0.42f * size, new Vector3(0.1f, 0.42f * size, 0.1f), StageKit.WoodDark);
            _k.Solid(p, GalioShapes.Barrel, at + Vector3.up * 0.76f * size, new Vector3(0.46f, 0.6f, 0.4f) * size, straw);
            _k.Box(p, at + Vector3.up * 0.88f * size, new Vector3(1.0f * size, 0.1f, 0.1f), StageKit.Wood);
            _k.Ball(p, at + Vector3.up * 1.2f * size, Vector3.one * 0.36f * size, straw);
            _k.Can(p, at + Vector3.up * 0.7f * size, new Vector3(0.5f, 0.03f, 0.44f) * size, Palette.Hex(0xB84A50));
            _k.Can(p, at + Vector3.up * 1.36f * size, new Vector3(0.36f, 0.06f, 0.36f) * size, StageKit.Iron);
        }

        private void House(Transform p, Transform live, int level)
        {
            var roof = Slate;
            Walls(p, new Vector3(0, 0, 0.6f), new Vector3(3.0f, 1.5f, 1.9f), Plaster);
            Walls(p, new Vector3(0, 1.45f, 0.6f), new Vector3(2.6f, 1.0f, 1.8f), Plaster);
            Roof(p, new Vector3(0, 2.42f, 0.6f), 3.1f, 1.5f, 2.1f, roof, false, Plaster);
            Door(p, new Vector3(0, 0, -0.38f), 0.62f, 1.0f, Palette.Hex(0x8A3F4C));
            // A porch, with the family's diamond over it.
            _k.Box(p, new Vector3(0, 1.22f, -0.62f), new Vector3(1.3f, 0.1f, 0.6f), roof, new Vector3(-14f, 0, 0));
            for (int side = -1; side <= 1; side += 2)
            {
                _k.Can(p, new Vector3(side * 0.54f, 0.58f, -0.82f), new Vector3(0.09f, 0.58f, 0.09f), StageKit.WoodDark);
                Window(p, new Vector3(side * 1.02f, 0.82f, -0.37f), 0.42f, 0.5f, Lit);
                Lamp(p, new Vector3(side * 0.5f, 0.95f, -0.98f), 0.22f, Palette.Torch);
            }

            Chimney(p, live, new Vector3(1.0f, 2.6f, 0.9f), 1.35f, 0.36f, true, new Color(0.78f, 0.7f, 0.82f, 0.36f), 3f);
            _k.Can(p, new Vector3(0, 4.06f, -0.4f), new Vector3(0.05f, 0.2f, 0.05f), Gold, default, 0.2f);
            _k.Box(p, new Vector3(0, 4.3f, -0.4f), new Vector3(0.2f, 0.2f, 0.06f), Gold, new Vector3(0, 0, 45f), 0.35f);

            // The nursery is the room upstairs: shuttered, then lit, then with a balcony, then with a gable of its own.
            var rose = Palette.Hex(0xFFB0A0);
            if (level <= 0)
            {
                Window(p, new Vector3(0, 1.98f, -0.31f), 0.6f, 0.56f, null);
                for (int side = -1; side <= 1; side += 2) _k.Box(p, new Vector3(side * 0.17f, 1.98f, -0.42f), new Vector3(0.32f, 0.64f, 0.05f), StageKit.Wood);
                return;
            }

            Window(p, new Vector3(0, 1.98f, -0.31f), 0.78f, 0.62f, rose);
            for (int side = -1; side <= 1; side += 2) _k.Box(p, new Vector3(side * 0.66f, 1.98f, -0.36f), new Vector3(0.3f, 0.74f, 0.05f), Palette.Hex(0x5E8FB8), new Vector3(0, side * -24f, 0));
            // The mobile turning in the window: three little stars.
            var mobile = _k.Pivot(live, "Mobile", new Vector3(0, 2.24f, -0.46f));
            for (int i = 0; i < 3; i++) _k.LiveSolid(mobile, GalioShapes.Block, new Vector3((i - 1) * 0.2f, -0.18f - (i % 2) * 0.1f, 0), new Vector3(0.09f, 0.09f, 0.03f), Palette.Hex(0x5A3A50), new Vector3(0, 0, 45f));
            _stage.Moves.Sway(mobile, Vector3.forward, 9f, 1.1f, 0f);
            if (level >= 2)
            {
                _k.Box(p, new Vector3(0, 1.52f, -0.6f), new Vector3(1.7f, 0.1f, 0.56f), StageKit.Wood);
                for (int i = 0; i < 7; i++) _k.Box(p, new Vector3(-0.78f + i * 0.26f, 1.72f, -0.84f), new Vector3(0.05f, 0.34f, 0.05f), StageKit.Cloth);
                _k.Box(p, new Vector3(0, 1.9f, -0.84f), new Vector3(1.72f, 0.06f, 0.08f), StageKit.Cloth);
                for (int side = -1; side <= 1; side += 2) _s.Tuft(p, new Vector3(side * 0.64f, 1.56f, -0.7f), 0.3f, Palette.Hex(0xE88AA0), 3);
                // Washing on a line, small shirts.
                _k.Box(p, new Vector3(1.95f, 1.0f, -0.3f), new Vector3(0.08f, 2f * 0.55f + 0.9f, 0.08f), StageKit.WoodDark);
                _k.Box(p, new Vector3(1.72f, 1.8f, -0.32f), new Vector3(0.6f, 0.02f, 0.02f), StageKit.Cloth);
            }

            if (level < 3) return;
            _k.Box(p, new Vector3(0, 2.72f, -0.36f), new Vector3(0.9f, 0.64f, 0.5f), Plaster);
            Roof(p, new Vector3(0, 3.02f, -0.36f), 1.14f, 0.55f, 0.66f, Palette.Hex(0x6E5A9A), false, Plaster);
            Window(p, new Vector3(0, 2.84f, -0.62f), 0.4f, 0.4f, rose, true);
            // A swing in the garden.
            for (int side = -1; side <= 1; side += 2) _k.Box(p, new Vector3(-2.05f + side * 0.32f, 0.62f, -0.55f), new Vector3(0.08f, 1.3f, 0.08f), StageKit.WoodDark, new Vector3(0, 0, side * 9f));
            _k.Box(p, new Vector3(-2.05f, 1.24f, -0.55f), new Vector3(0.8f, 0.08f, 0.08f), StageKit.WoodDark);
            var swing = _k.Pivot(live, "Swing", new Vector3(-2.05f, 1.2f, -0.55f));
            for (int side = -1; side <= 1; side += 2) _k.LiveSolid(swing, GalioShapes.Block, new Vector3(side * 0.16f, -0.4f, 0), new Vector3(0.025f, 0.8f, 0.025f), StageKit.Cloth);
            _k.LiveSolid(swing, GalioShapes.Block, new Vector3(0, -0.8f, 0), new Vector3(0.42f, 0.06f, 0.2f), Palette.Hex(0xD8485E));
            _stage.Moves.Sway(swing, Vector3.right, 20f, 1.6f, 1f);
        }

        private void Vault(Transform p, Transform live, int level)
        {
            // A doorway cut into the terrace: it is there from the start, boarded up.
            var rim = level >= 3 ? Color.Lerp(StoneLight, Gold, 0.3f) : level >= 2 ? StoneLight : Stone;
            _k.Box(p, new Vector3(0, 0.78f, 0.35f), new Vector3(3.1f, 1.75f, 0.9f), StoneDark);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int c = 0; c < 3; c++) _k.Solid(p, GalioShapes.Block, new Vector3(side * 0.98f, 0.28f + c * 0.52f, -0.16f), new Vector3(0.5f, 0.5f, 0.42f), Color.Lerp(rim, StoneDark, (c & 1) * 0.35f));
            }

            _k.Solid(p, GalioShapes.Block, new Vector3(0, 1.76f, -0.14f), new Vector3(2.7f, 0.4f, 0.5f), rim);
            _k.Box(p, new Vector3(0, 0.78f, -0.12f), new Vector3(1.5f, 1.56f, 0.06f), Palette.Hex(0x1E1528));
            if (level <= 0)
            {
                for (int i = 0; i < 3; i++) _k.Box(p, new Vector3(0, 0.4f + i * 0.4f, -0.3f), new Vector3(1.75f, 0.2f, 0.07f), i % 2 == 0 ? StageKit.Wood : StageKit.WoodLight, new Vector3(0, 0, i == 1 ? -9f : 6f));
                _k.Solid(p, GalioShapes.Lump, new Vector3(0.7f, 0.1f, -0.6f), new Vector3(0.6f, 0.3f, 0.4f), Stone);
                return;
            }

            if (level == 1)
            {
                // Oak and iron straps.
                _k.Box(p, new Vector3(0, 0.74f, -0.24f), new Vector3(1.36f, 1.44f, 0.14f), StageKit.Wood);
                for (int i = 0; i < 3; i++) _k.Box(p, new Vector3(-0.45f + i * 0.45f, 0.74f, -0.31f), new Vector3(0.03f, 1.42f, 0.02f), StageKit.WoodDark);
                for (int i = 0; i < 2; i++) _k.Box(p, new Vector3(0, 0.38f + i * 0.7f, -0.33f), new Vector3(1.38f, 0.14f, 0.04f), StageKit.Iron);
                _k.Solid(p, GalioShapes.Block, new Vector3(0.36f, 0.74f, -0.36f), new Vector3(0.28f, 0.34f, 0.08f), Gold, default, 0.15f);
            }
            else
            {
                // A round door on a hub, iron first and gold in the end.
                var metal = level >= 3 ? Palette.Hex(0xC8892E) : Palette.Hex(0x9A94AE);
                var trim = level >= 3 ? Palette.Hex(0xF0B848) : Palette.Hex(0xC8C4D8);
                float shine = level >= 3 ? 0.06f : 0f;
                _k.Can(p, new Vector3(0, 0.8f, -0.24f), new Vector3(1.6f, 0.1f, 1.6f), metal, new Vector3(90f, 0, 0), shine);
                _k.Ring(p, new Vector3(0, 0.8f, -0.36f), new Vector3(1.42f, 0.9f, 1.42f), trim, new Vector3(90f, 0, 0), shine);
                _k.Can(p, new Vector3(0, 0.8f, -0.4f), new Vector3(0.42f, 0.08f, 0.42f), trim, new Vector3(90f, 0, 0), shine);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4f;
                    _k.Can(p, new Vector3(Mathf.Cos(a) * 0.56f, 0.8f + Mathf.Sin(a) * 0.56f, -0.37f), new Vector3(0.14f, 0.05f, 0.14f), trim, new Vector3(90f, 0, 0), shine);
                    if (i % 2 == 0) _k.Box(p, new Vector3(Mathf.Cos(a) * 0.2f, 0.8f + Mathf.Sin(a) * 0.2f, -0.48f), new Vector3(0.44f, 0.08f, 0.06f), StageKit.Iron, new Vector3(0, 0, i * 45f));
                }
            }

            for (int side = -1; side <= 1; side += 2) Lamp(p, new Vector3(side * 1.02f, 1.22f, -0.5f), 0.28f, Palette.Torch);
            if (level < 2) return;
            _s.Coins(p, new Vector3(-1.05f, 0.02f, -0.8f), level >= 3 ? 0.62f : 0.36f, level >= 3 ? 26 : 12, 0.2f, 3);
            if (level < 3) return;
            _s.Coins(p, new Vector3(1.15f, 0.02f, -0.85f), 0.5f, 18, 0.2f, 8);
            _k.Shine(p, MeshFactory.Quad, new Vector3(0, 0.7f, -0.9f), new Vector3(3.6f, 2.4f, 1f), Gold.WithAlpha(0.12f));
            _stage.Fx.Motes(live, new Vector3(0, 0.6f, -0.9f), new Vector3(2.6f, 0.9f, 0.4f), new Color(1f, 0.85f, 0.4f, 0.9f), 5f, 0.07f);
        }

        private void MapRoom(Transform p, Transform live, int level)
        {
            if (level <= 0)
            {
                Plot(p, 1.7f, 1.5f);
                return;
            }

            var teal = Palette.Hex(0x6FD0E8);
            float high = level == 1 ? 1.7f : level == 2 ? 2.7f : 3.0f;
            _k.Prism(p, 8, new Vector3(0, high * 0.5f, 0.35f), new Vector3(1.36f, high, 1.36f), Stone);
            _k.Prism(p, 8, new Vector3(0, 0.18f, 0.35f), new Vector3(1.6f, 0.38f, 1.6f), StoneDark);
            for (int i = 0; i < Mathf.RoundToInt(high / 0.42f); i++) _k.Solid(p, GalioShapes.Block, new Vector3((i % 2 - 0.5f) * 0.56f, 0.55f + i * 0.4f, -0.31f), new Vector3(0.4f, 0.22f, 0.06f), StoneLight);
            Door(p, new Vector3(0, 0, -0.33f), 0.42f, 0.78f, Palette.Hex(0x3C6E8A));
            _k.Prism(p, 8, new Vector3(0, high + 0.05f, 0.35f), new Vector3(1.7f, 0.2f, 1.7f), StoneLight);
            for (int i = 0; i < 8; i++)
            {
                float a = (i + 0.5f) * Mathf.PI / 4f;
                _k.Solid(p, GalioShapes.Block, new Vector3(Mathf.Cos(a) * 0.74f, high + 0.28f, 0.35f + Mathf.Sin(a) * 0.74f), new Vector3(0.3f, 0.28f, 0.2f), Stone, new Vector3(0, 90f - a * Mathf.Rad2Deg, 0));
            }

            if (level >= 2) Window(p, new Vector3(0, high - 0.62f, -0.34f), 0.36f, 0.5f, teal);
            if (level < 3)
            {
                // A flag to walk by, then a telescope beside it.
                _k.Can(p, new Vector3(-0.3f, high + 0.75f, 0.35f), new Vector3(0.06f, 0.75f, 0.06f), StageKit.WoodDark);
                Banner(live, new Vector3(-0.02f, high + 1.45f, 0.35f), 0.5f, teal, 1f);
                if (level < 2) return;
                _k.Box(p, new Vector3(0.36f, high + 0.4f, 0.2f), new Vector3(0.08f, 0.5f, 0.08f), StageKit.WoodDark);
                _k.Can(p, new Vector3(0.44f, high + 0.76f, 0.05f), new Vector3(0.17f, 0.42f, 0.17f), Gold, new Vector3(-20f, 0, -52f), 0.15f);
                return;
            }

            // An armillary sphere, turning.
            _k.Can(p, new Vector3(0, high + 0.4f, 0.35f), new Vector3(0.12f, 0.3f, 0.12f), Gold);
            var globe = _k.Pivot(live, "Globe", new Vector3(0, high + 1.35f, 0.35f), new Vector3(0, 0, 22f));
            var turn = _k.Pivot(globe, "Turn", Vector3.zero);
            _k.LiveSolid(turn, MeshFactory.Torus, Vector3.zero, new Vector3(1.4f, 0.7f, 1.4f), Palette.Hex(0xC8892E), default, 0.08f);
            _k.LiveSolid(turn, MeshFactory.Torus, Vector3.zero, new Vector3(1.36f, 0.7f, 1.36f), Palette.Hex(0xC8892E), new Vector3(90f, 0, 0), 0.08f);
            _k.LiveSolid(turn, MeshFactory.Torus, Vector3.zero, new Vector3(1.3f, 0.7f, 1.3f), Palette.Hex(0xE0A844), new Vector3(90f, 0, 60f), 0.1f);
            _k.LiveSolid(globe, MeshFactory.Primitive(PrimitiveType.Sphere), Vector3.zero, Vector3.one * 0.46f, teal, default, 0.8f);
            _stage.Moves.Spin(turn, Vector3.up, 26f);
            _k.Shine(p, MeshFactory.Quad, new Vector3(0, high + 1.35f, -0.4f), Vector3.one * 2.6f, teal.WithAlpha(0.2f));
        }

        /// <summary>The family's tree. Every step of the legacy hangs one more lantern in it.</summary>
        private void OldTree(Transform p, int steps)
        {
            var bark = Palette.Hex(0x5E4450);
            _k.Can(p, new Vector3(0, 0.95f, 0), new Vector3(0.62f, 0.95f, 0.62f), bark, new Vector3(0, 0, 3f));
            _k.Cone(p, new Vector3(0, 0.35f, 0), new Vector3(1.3f, 0.9f, 1.2f), bark);
            _k.Can(p, new Vector3(-0.62f, 2.1f, 0), new Vector3(0.3f, 0.72f, 0.3f), bark, new Vector3(0, 0, 46f));
            _k.Can(p, new Vector3(0.68f, 2.15f, 0), new Vector3(0.3f, 0.8f, 0.3f), bark, new Vector3(0, 0, -44f));
            var leaf = Palette.Hex(0x9A4A6A);
            var leafLight = Palette.Hex(0xD0708A);
            Vector4[] crowns = { new Vector4(-1.2f, 2.9f, 0.1f, 1.7f), new Vector4(1.2f, 3.0f, 0.1f, 1.8f), new Vector4(0f, 3.5f, 0.2f, 2.3f), new Vector4(-0.5f, 2.7f, -0.6f, 1.5f), new Vector4(0.65f, 2.75f, -0.6f, 1.4f), new Vector4(0.1f, 4.2f, 0.1f, 1.5f) };
            for (int i = 0; i < crowns.Length; i++)
            {
                var c = crowns[i];
                _k.Solid(p, GalioShapes.Lump, new Vector3(c.x, c.y, c.z), new Vector3(c.w, c.w * 0.7f, c.w * 0.9f), Color.Lerp(leaf, leafLight, (i % 3) * 0.32f), new Vector3(0, i * 50f, 0));
            }

            for (int i = 0; i < Mathf.Min(steps, 18); i++)
            {
                float a = i * 2.39996f;
                float r = Mathf.Sqrt((i + 0.6f) / 18f);
                var at = new Vector3(Mathf.Cos(a) * r * 1.75f, 3.05f + Mathf.Sin(a) * r * 1.15f, -1.45f + r * 0.5f);
                _k.Box(p, at + Vector3.up * 0.17f, new Vector3(0.02f, 0.2f, 0.02f), StageKit.WoodDark);
                _k.Ball(p, at, new Vector3(0.18f, 0.22f, 0.18f), Lit, default, 0.95f);
                _k.Shine(p, MeshFactory.Quad, at + new Vector3(0, 0, -0.15f), Vector3.one * 0.95f, Lit.WithAlpha(0.42f));
            }
        }
    }
}
