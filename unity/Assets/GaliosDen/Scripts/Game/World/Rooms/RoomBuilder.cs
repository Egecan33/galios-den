using System.Collections.Generic;
using GaliosDen.Core.Minigames;
using GaliosDen.Core.World;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.World
{
    /// <summary>
    /// Builds the nine event-room setpieces. Coordinates are local to the
    /// room's origin on the corridor centre line: x across, y up, z ahead.
    /// Static parts go under the static root (baked by the caller); anchors,
    /// lights and moving parts go under the live root. Each room returns the
    /// camera pose that frames it and an outcome animation.
    /// </summary>
    internal sealed class RoomBuilder
    {
        public const float GlyphRadius = 1.3f;
        public const float LaneLength = 6f;
        public const float HeroBack = 1.2f;
        public const float ResolveSeconds = 0.6f;

        private const float LaneWidth = 1f;
        private const float DoorZ = 2.5f;
        private const float WallZ = 2.6f;
        private const float SealY = 2.45f;

        private static readonly Color Oak = Palette.Hex(0x7A4A2A);
        private static readonly Color OakDark = Palette.Hex(0x553220);
        private static readonly Color IronDark = Palette.Hex(0x2E2B33);
        private static readonly Color IronLight = Palette.Hex(0x6A6E7A);
        private static readonly Color Wax = Palette.Hex(0xEDE3C8);

        private readonly WorldKit _k;
        private readonly WorldFx _fx;
        private readonly BiomeTheme _t;
        private readonly Transform _static;
        private readonly Transform _live;
        private readonly WorldMotion _motion;
        private readonly Dictionary<string, Transform> _anchors;
        private readonly System.Random _random = new System.Random(4242);

        public RoomBuilder(WorldKit kit, WorldFx fx, BiomeTheme theme, Transform staticRoot, Transform liveRoot, WorldMotion motion, Dictionary<string, Transform> anchors)
        {
            _k = kit;
            _fx = fx;
            _t = theme;
            _static = staticRoot;
            _live = liveRoot;
            _motion = motion;
            _anchors = anchors;
        }

        /// <summary>Generated meshes to release once the static parts are baked.</summary>
        public List<Mesh> Scratch { get; } = new List<Mesh>();

        /// <summary>Generated meshes that live parts share; release them when the room goes.</summary>
        public List<Mesh> Owned { get; } = new List<Mesh>();

        /// <summary>What a built room hands back to the view.</summary>
        public sealed class Result
        {
            public Vector3 CameraPosition;
            public Vector3 CameraFocus;
            public float CameraFov;

            /// <summary>
            /// Width over height of the narrowest screen that shows the whole room at
            /// <see cref="CameraFov"/>; a narrower phone opens the view up instead of
            /// cropping the sides. 0: the vertical field of view holds everywhere.
            /// </summary>
            public float CameraAspect;

            /// <summary>The centrepiece an outcome flashes on.</summary>
            public Transform Focus;

            /// <summary>Poses the outcome animation: success or not, and eased progress 0..1.</summary>
            public System.Action<bool, float> Resolve;
        }

        public Result Build(MinigameId id)
        {
            switch (id)
            {
                case MinigameId.Lockpick: return Chest();
                case MinigameId.SpikeRun: return SpikeRun();
                case MinigameId.RuneDoor: return RuneDoor();
                case MinigameId.Brew: return Brew();
                case MinigameId.RatChase: return RatHole();
                case MinigameId.SkullCups: return GamblersTable();
                case MinigameId.DartHall: return DartGallery();
                case MinigameId.ChainHaul: return SunkenChest();
                default: return Anvil();
            }
        }

        // ---------- Treasure Chest (Lockpick) ----------

        private Result Chest()
        {
            var k = _k;
            const float z = 1.2f;
            Dais(new Vector3(0, 0, z), 1.25f);

            var body = k.Pivot(_static, "Chest", new Vector3(0, 0.15f, z));
            k.Box(body, new Vector3(0, 0.31f, 0), new Vector3(1.3f, 0.62f, 0.82f), Oak);
            for (int i = 0; i < 3; i++)
            {
                k.Box(body, new Vector3(0, 0.12f + i * 0.2f, -0.415f), new Vector3(1.26f, 0.02f, 0.01f), OakDark);
            }

            for (int side = -1; side <= 1; side += 2)
            {
                k.Box(body, new Vector3(side * 0.45f, 0.31f, 0), new Vector3(0.1f, 0.64f, 0.85f), IronDark);
                for (int end = -1; end <= 1; end += 2)
                {
                    k.Box(body, new Vector3(side * 0.62f, 0.04f, end * 0.38f), new Vector3(0.12f, 0.1f, 0.12f), Palette.Gold, default, 0.3f);
                }
            }

            // The lid hinges at the back top edge; mimic teeth peek under its front lip.
            var hinge = k.Pivot(_live, "Hinge", new Vector3(0, 0.77f, z + 0.41f));
            var lid = k.Pivot(hinge, "Lid", Vector3.zero);
            k.LiveSolid(lid, MeshFactory.Primitive(PrimitiveType.Cylinder), new Vector3(0, 0, -0.41f), new Vector3(0.82f, 0.65f, 0.82f), Oak, new Vector3(0, 0, 90f));
            for (int side = -1; side <= 1; side += 2)
            {
                k.LiveSolid(lid, MeshFactory.Primitive(PrimitiveType.Cylinder), new Vector3(side * 0.45f, 0, -0.41f), new Vector3(0.86f, 0.05f, 0.86f), IronDark, new Vector3(0, 0, 90f));
            }

            for (int i = 0; i < 6; i++)
            {
                k.LiveSolid(lid, MeshFactory.Cone, new Vector3(-0.5f + i * 0.2f, -0.03f, -0.82f), new Vector3(0.06f, 0.1f, 0.06f), Palette.Hex(0xF4EEDC), new Vector3(180f, 0, 0));
            }

            _motion.Rattle(lid, Vector3.right, 5f, 2.6f, 0.4f);

            // The padlock: plate, body, shackle and keyhole.
            k.Box(body, new Vector3(0, 0.47f, -0.43f), new Vector3(0.36f, 0.36f, 0.04f), Palette.GoldDark);
            k.Box(_static, new Vector3(0, 0.5f, z - 0.49f), new Vector3(0.28f, 0.25f, 0.1f), Palette.Gold, default, 0.12f);
            k.Ring(_static, new Vector3(0, 0.665f, z - 0.485f), new Vector3(0.21f, 0.28f, 0.21f), IronLight, new Vector3(90f, 0, 0), 0.05f);
            k.Ball(_static, new Vector3(0, 0.53f, z - 0.545f), Vector3.one * 0.07f, Palette.Night);
            k.Box(_static, new Vector3(0, 0.47f, z - 0.545f), new Vector3(0.035f, 0.08f, 0.02f), Palette.Night);
            var lockAnchor = Anchor("Lock", new Vector3(0, 0.5f, z - 0.55f));
            var glint = k.LiveShine(_live, MeshFactory.Quad, new Vector3(0.08f, 0.6f, z - 0.6f), Vector3.one * 0.42f, Palette.Perfect.WithAlpha(0.4f));
            _motion.Pulse(glint.GetComponent<Renderer>(), Palette.Perfect.WithAlpha(0.4f), 0.8f, 2.4f, 0f);
            Anchor("Chest", new Vector3(0, 0.6f, z));

            // Spilled gold and a couple of gems.
            for (int side = -1; side <= 1; side += 2)
            {
                var pile = new Vector3(side * 0.85f, 0.15f, z - 0.55f);
                for (int i = 0; i < 7; i++)
                {
                    k.Can(_static, pile + new Vector3(Range(-0.2f, 0.2f), 0.012f + i * 0.022f, Range(-0.2f, 0.2f)), new Vector3(0.16f, 0.012f, 0.16f), Palette.Gold, new Vector3(Range(-8f, 8f), 0, Range(-8f, 8f)), 0.08f);
                }
            }

            k.Prism(_static, 6, new Vector3(0.62f, 0.2f, z - 0.7f), new Vector3(0.12f, 0.1f, 0.12f), Palette.Health, new Vector3(0, 20f, 0), 0.9f);
            k.Prism(_static, 6, new Vector3(-0.55f, 0.2f, z - 0.78f), new Vector3(0.1f, 0.09f, 0.1f), Palette.HeroTunic, new Vector3(0, 50f, 0), 0.9f);

            var light = k.Lamp(_live, new Vector3(0.3f, 2.4f, z - 1.0f), Palette.Ember, 5.5f, 1.8f);
            _motion.Flicker(light, 0.08f, 3f);
            k.Pool(_static, new Vector3(0, 0.16f, z), 2.6f, Palette.Ember.WithAlpha(0.25f));
            k.Halo(_static, new Vector3(0, 0.8f, z - 0.2f), 2.4f, Palette.Ember.WithAlpha(0.14f));
            _fx.Embers(_live, new Vector3(0, 0.3f, z), new Vector3(1.6f, 0.2f, 1.2f), Palette.Gold, 6f);
            Corners(new Vector3(0, 0, z));

            return new Result
            {
                CameraPosition = new Vector3(0.5f, 2.6f, z - 3.5f),
                CameraFocus = new Vector3(0, 0.55f, z),
                CameraFov = 48f,
                Focus = lockAnchor,
                Resolve = (ok, e) => hinge.localRotation = Quaternion.Euler(ok ? -78f * e : Mathf.Sin(e * Mathf.PI * 6f) * 10f * (1f - e), 0, 0),
            };
        }

        // ---------- Trap Corridor (Spike Run) ----------

        private Result SpikeRun()
        {
            var k = _k;
            const int rows = 6;
            var spikes = k.Model("Spikes", root =>
            {
                for (int i = 0; i < 5; i++)
                {
                    var p = i == 4 ? Vector3.zero : new Vector3((i & 1) == 0 ? -0.22f : 0.22f, 0, i < 2 ? -0.22f : 0.22f);
                    k.Cone(root, p + Vector3.up * 0.3f, new Vector3(0.17f, 0.6f, 0.17f), Palette.SteelDark);
                    k.Cone(root, p + Vector3.up * 0.53f, new Vector3(0.06f, 0.14f, 0.06f), Palette.Steel);
                    k.Can(root, p + Vector3.up * 0.02f, new Vector3(0.2f, 0.02f, 0.2f), IronDark);
                }
            });
            if (spikes != null) Owned.Add(spikes);

            for (int lane = 0; lane < 3; lane++)
            {
                float x = (lane - 1) * LaneWidth;
                var laneAnchor = Anchor("Lane" + lane, new Vector3(x, 0, 0));
                var end = new GameObject("End").transform;
                end.SetParent(laneAnchor, false);
                end.localPosition = new Vector3(0, 0, LaneLength);
                for (int r = 0; r < rows; r++)
                {
                    float z = 0.5f + r;
                    var plate = Color.Lerp(Palette.Night, _t.StoneDark, (lane + r) % 2 == 0 ? 0.35f : 0.7f);
                    k.Box(_static, new Vector3(x, 0.03f, z), new Vector3(0.9f, 0.06f, 0.9f), plate);
                    for (int h = 0; h < 5; h++)
                    {
                        var p = h == 4 ? Vector3.zero : new Vector3((h & 1) == 0 ? -0.22f : 0.22f, 0, h < 2 ? -0.22f : 0.22f);
                        k.Box(_static, new Vector3(x, 0.061f, z) + p, new Vector3(0.12f, 0.01f, 0.12f), Palette.Night);
                    }

                    if (spikes == null) continue;
                    var cluster = k.Instance(_live, spikes, new Vector3(x, 0.06f, z), new Vector3(0, (lane * 7 + r * 13) % 90, 0), Vector3.one);
                    _motion.Spike(cluster, 0.55f, 2.4f, r * 0.32f + lane * 0.5f);
                }
            }

            // Low kerbs between the lanes and raised stone edges outside them.
            for (int side = -1; side <= 1; side += 2)
            {
                k.Box(_static, new Vector3(side * 0.5f, 0.05f, LaneLength * 0.5f), new Vector3(0.08f, 0.1f, LaneLength + 0.2f), _t.Trim, default, 0.15f);
                k.Box(_static, new Vector3(side * 1.55f, 0.12f, LaneLength * 0.5f), new Vector3(0.2f, 0.24f, LaneLength + 0.2f), _t.StoneLight);
            }

            k.Box(_static, new Vector3(0, 0.02f, -0.15f), new Vector3(3.2f, 0.04f, 0.16f), Color.Lerp(Palette.Heavy, Palette.Night, 0.25f), default, 0.1f);
            for (int side = -1; side <= 1; side += 2)
            {
                var post = new Vector3(side * 1.85f, 0, -0.2f);
                k.Can(_static, post + Vector3.up * 0.7f, new Vector3(0.08f, 0.7f, 0.08f), Palette.Wood);
                SkullAt(post + Vector3.up * 1.42f, 0.34f, side * -20f);
            }

            var light = k.Lamp(_live, new Vector3(0, 3.2f, 2.5f), Color.Lerp(_t.Accent, Color.white, 0.5f), 8f, 1.4f);
            _motion.Flicker(light, 0.06f, 7f);
            k.Pool(_static, new Vector3(0, 0.07f, 2.5f), 5f, Color.Lerp(_t.Accent, Color.white, 0.5f).WithAlpha(0.12f));
            _fx.Motes(_live, new Vector3(0, 1.2f, 3f), new Vector3(3f, 2f, 6f), _t.Mote.WithAlpha(0.4f), 8f, 0.05f);

            return new Result
            {
                CameraPosition = new Vector3(0, 4.7f, -3.1f),
                CameraFocus = new Vector3(0, 0, 2.7f),
                CameraFov = 54f,
                Focus = Anchor("Lane1"),
                Resolve = null,
            };
        }

        // ---------- Rune Door ----------

        private Result RuneDoor()
        {
            var k = _k;
            var stone = _t.Stone;
            for (int side = -1; side <= 1; side += 2)
            {
                k.Box(_static, new Vector3(side * 2.05f, 2.6f, DoorZ), new Vector3(0.9f, 5.2f, 1.1f), stone);
                k.Box(_static, new Vector3(side * 2.05f, 0.2f, DoorZ), new Vector3(1.1f, 0.4f, 1.3f), _t.StoneLight);
                k.Box(_static, new Vector3(side * 1.62f, 2.4f, DoorZ - 0.5f), new Vector3(0.08f, 4.6f, 0.08f), _t.Trim, default, 0.2f);
            }

            k.Box(_static, new Vector3(0, 5.4f, DoorZ), new Vector3(5.2f, 1.0f, 1.2f), _t.StoneLight);
            k.Box(_static, new Vector3(0, 4.88f, DoorZ - 0.56f), new Vector3(3.3f, 0.1f, 0.1f), _t.Trim, default, 0.25f);
            k.Box(_static, new Vector3(0, 0.06f, DoorZ - 0.7f), new Vector3(3.4f, 0.12f, 0.8f), _t.StoneLight);

            var door = Color.Lerp(_t.StoneDark, IronDark, 0.4f);
            var leaves = new Transform[2];
            for (int side = -1; side <= 1; side += 2)
            {
                var leaf = k.Pivot(_live, side < 0 ? "LeafL" : "LeafR", new Vector3(side * 0.8f, 0, DoorZ));
                leaves[side < 0 ? 0 : 1] = leaf;
                int hand = side;
                var model = k.Model("Rune Leaf", root => RuneLeaf(root, hand, door));
                if (model == null) continue;
                Owned.Add(model);
                k.Instance(leaf, model, Vector3.zero, Vector3.zero, Vector3.one);
            }

            // The seal: a turning rune circle with a soft disc of light behind it.
            const float cy = SealY;
            var centre = Anchor("GlyphCenter", new Vector3(0, cy, DoorZ - 0.25f));
            var glow = Color.Lerp(_t.Accent, _t.AccentAlt, 0.3f);
            k.Halo(_static, new Vector3(0, cy, DoorZ - 0.21f), GlyphRadius * 2.6f, glow.WithAlpha(0.28f));
            var seal = k.Pivot(_live, "Seal", new Vector3(0, cy, DoorZ - 0.24f), new Vector3(-90f, 0, 0));
            var circle = k.LiveShine(seal, WorldMeshes.RuneCircle, Vector3.zero, new Vector3(GlyphRadius * 2f, 1f, GlyphRadius * 2f), glow.WithAlpha(0.95f));
            _motion.Spin(seal, Vector3.up, 7f);
            _motion.Pulse(circle.GetComponent<Renderer>(), glow.WithAlpha(0.95f), 0.25f, 1.7f, 0f);

            // The three glyphs to trace, hovering above the door.
            for (int i = 0; i < 3; i++)
            {
                var g = k.Pivot(_live, "Glyph" + i, new Vector3((i - 1) * 0.95f, 4.25f, DoorZ - 0.6f), new Vector3(-90f, 0, (i - 1) * 12f));
                k.LiveShine(g, WorldMeshes.Glyph, Vector3.zero, Vector3.one * 0.55f, glow.WithAlpha(0.8f));
                _motion.Bob(g, 0.06f, 1.6f, i * 2.1f);
            }

            for (int side = -1; side <= 1; side += 2)
            {
                var at = new Vector3(side * 1.95f, 0, 0.9f);
                k.Can(_static, at + Vector3.up * 0.4f, new Vector3(0.36f, 0.4f, 0.36f), _t.StoneLight);
                k.Ball(_static, at + Vector3.up * 0.86f, new Vector3(0.6f, 0.26f, 0.6f), _t.Trim);
                FlameAt(at + Vector3.up * 0.9f, 0.7f, _t.Fire, _t.FireCore, side < 0);
                k.Halo(_static, at + new Vector3(0, 1.3f, -0.2f), 1.8f, _t.Fire.WithAlpha(0.3f));
            }

            k.Pool(_static, new Vector3(0, 0.13f, DoorZ - 1.2f), 4f, glow.WithAlpha(0.2f));
            _fx.Motes(_live, new Vector3(0, 2.4f, DoorZ - 1f), new Vector3(3.5f, 4f, 2f), glow.WithAlpha(0.5f), 10f, 0.06f);
            var lamp = k.Lamp(_live, new Vector3(0, cy, DoorZ - 1.4f), glow, 6f, 1.3f);
            _motion.Flicker(lamp, 0.1f, 11f);

            return new Result
            {
                CameraPosition = new Vector3(0, 2.9f, DoorZ - 6.8f),
                CameraFocus = new Vector3(0, cy + 0.1f, DoorZ),
                CameraFov = 56f,
                Focus = centre,
                Resolve = (ok, e) =>
                {
                    if (!ok) return;
                    leaves[0].localPosition = new Vector3(-0.8f - 1.5f * e, 0, DoorZ);
                    leaves[1].localPosition = new Vector3(0.8f + 1.5f * e, 0, DoorZ);
                    seal.localScale = Vector3.one * (1f + e * 0.4f);
                },
            };
        }

        /// <summary>
        /// One door leaf round its own middle: a panelled slab with iron straps
        /// and its half of the stone ring that holds the seal, so the ring
        /// parts with the doors.
        /// </summary>
        private void RuneLeaf(Transform root, int side, Color door)
        {
            var k = _k;
            var edge = Color.Lerp(door, Color.white, 0.1f);
            k.Box(root, new Vector3(0, 2.4f, 0), new Vector3(1.58f, 4.8f, 0.36f), door);
            k.Box(root, new Vector3(0, 2.4f, -0.17f), new Vector3(1.38f, 4.5f, 0.06f), edge);
            k.Box(root, new Vector3(0, 2.4f, -0.19f), new Vector3(1.24f, 4.36f, 0.04f), Color.Lerp(door, Palette.Night, 0.35f));
            for (int i = 0; i < 2; i++)
            {
                float y = i == 0 ? 0.55f : 4.42f;
                k.Box(root, new Vector3(0, y, -0.22f), new Vector3(1.44f, 0.2f, 0.05f), IronDark);
                for (int b = 0; b < 4; b++)
                {
                    k.Ball(root, new Vector3(-0.54f + b * 0.36f, y, -0.25f), Vector3.one * 0.09f, IronLight);
                }
            }

            const int blocks = 7;
            const float ring = GlyphRadius * 1.15f;
            float arc = Mathf.PI * ring / blocks;
            for (int i = 0; i < blocks; i++)
            {
                float a = -Mathf.PI * 0.5f + (i + 0.5f) * Mathf.PI / blocks;
                var at = new Vector3(side * (Mathf.Cos(a) * ring - 0.8f), SealY + Mathf.Sin(a) * ring, -0.24f);
                float turn = (side > 0 ? a : Mathf.PI - a) * Mathf.Rad2Deg + 90f;
                var tone = Color.Lerp(_t.StoneLight, _t.StoneDark, (i & 1) == 0 ? 0.12f : 0.34f);
                k.Box(root, at, new Vector3(arc - 0.03f, 0.27f, 0.12f), tone, new Vector3(0, 0, turn));
                k.Box(root, at + new Vector3(0, 0, -0.06f), new Vector3(arc - 0.11f, 0.17f, 0.04f), Color.Lerp(tone, Color.white, 0.07f), new Vector3(0, 0, turn));
            }
        }

        // ---------- Alchemist's Table (Brew) ----------

        private Result Brew()
        {
            var k = _k;
            const float z = 1.4f;
            const float top = 0.95f;
            k.Box(_static, new Vector3(0, top - 0.05f, z), new Vector3(2.1f, 0.1f, 1.25f), Oak);
            k.Box(_static, new Vector3(0, top - 0.11f, z), new Vector3(1.95f, 0.06f, 1.1f), OakDark);
            for (int i = 0; i < 4; i++)
            {
                k.Box(_static, new Vector3((i & 1) == 0 ? -0.92f : 0.92f, (top - 0.1f) * 0.5f, z + (i < 2 ? -0.5f : 0.5f)), new Vector3(0.12f, top - 0.1f, 0.12f), OakDark);
            }

            k.Box(_static, new Vector3(0, top + 0.005f, z), new Vector3(1.3f, 0.01f, 0.95f), Palette.Hex(0x3A2A4A));
            k.Shadow(_static, new Vector3(0, 0, z), 2.8f, 0.45f);

            // Four flasks, each its own colour and its own shape, so colour never carries the sequence alone.
            var colors = new[] { Palette.Health, Palette.Hex(0x4DA3FF), Palette.Good, Palette.Gold };
            for (int i = 0; i < 4; i++)
            {
                float fx = (i & 1) == 0 ? -0.4f : 0.4f;
                float fz = z + (i < 2 ? 0.26f : -0.26f);
                var at = new Vector3(fx, top, fz);
                var c = colors[i];
                float centreY;
                switch (i)
                {
                    case 0:
                        k.Ball(_static, at + Vector3.up * 0.19f, Vector3.one * 0.36f, c, default, 0.4f);
                        centreY = 0.19f;
                        break;
                    case 1:
                        k.Can(_static, at + Vector3.up * 0.2f, new Vector3(0.22f, 0.2f, 0.22f), c, default, 0.4f);
                        centreY = 0.2f;
                        break;
                    case 2:
                        k.Cone(_static, at + Vector3.up * 0.19f, new Vector3(0.38f, 0.38f, 0.38f), c, default, 0.4f);
                        centreY = 0.14f;
                        break;
                    default:
                        k.Box(_static, at + Vector3.up * 0.17f, new Vector3(0.26f, 0.34f, 0.26f), c, new Vector3(0, 20f, 0), 0.4f);
                        centreY = 0.17f;
                        break;
                }

                float neck = i == 1 ? 0.46f : 0.38f;
                k.Can(_static, at + Vector3.up * neck, new Vector3(0.09f, 0.07f, 0.09f), Color.Lerp(c, Color.white, 0.55f), default, 0.3f);
                k.Can(_static, at + Vector3.up * (neck + 0.09f), new Vector3(0.1f, 0.04f, 0.1f), Palette.Hex(0xB08A5A));
                k.Ball(_static, at + new Vector3(-0.07f, centreY + 0.08f, -0.12f), Vector3.one * 0.05f, Color.white, default, 2f);
                var anchor = Anchor("Flask" + i, at + Vector3.up * centreY);
                var halo = k.LiveShine(_live, MeshFactory.Quad, at + new Vector3(0, centreY + 0.05f, -0.05f), new Vector3(0.75f, 0.75f, 1f), c.WithAlpha(0.35f), new Vector3(40f, 0, 0));
                _motion.Pulse(halo.GetComponent<Renderer>(), c.WithAlpha(0.35f), 0.35f, 2f + i * 0.4f, i * 1.3f);
            }

            // Odds and ends: a mortar, a book, a candle, a skull.
            k.Can(_static, new Vector3(0.82f, top + 0.08f, z + 0.38f), new Vector3(0.2f, 0.08f, 0.2f), _t.StoneLight);
            k.Box(_static, new Vector3(0.86f, top + 0.18f, z + 0.36f), new Vector3(0.04f, 0.26f, 0.04f), _t.StoneLight, new Vector3(0, 0, 25f));
            k.Box(_static, new Vector3(-0.8f, top + 0.04f, z + 0.35f), new Vector3(0.36f, 0.07f, 0.46f), Palette.Hex(0x6E2A2A), new Vector3(0, -15f, 0));
            k.Can(_static, new Vector3(-0.72f, top + 0.15f, z - 0.42f), new Vector3(0.08f, 0.15f, 0.08f), Wax, default, 0.3f);
            FlameAt(new Vector3(-0.72f, top + 0.31f, z - 0.42f), 0.2f, Palette.Torch, Palette.Hex(0xFFF1C2), true);
            SkullAt(new Vector3(0.7f, top, z - 0.42f), 0.22f, -30f);
            k.Pool(_static, new Vector3(-0.72f, top + 0.012f, z - 0.42f), 0.8f, Palette.Torch.WithAlpha(0.22f));

            // The cauldron, bubbling on its fire behind the table.
            var pot = new Vector3(0.45f, 0, z + 1.5f);
            var brew = _t.Id == BiomeId.HexLibrary ? _t.Accent : Palette.Good;
            k.Ball(_static, pot + Vector3.up * 0.62f, new Vector3(1.15f, 0.85f, 1.15f), IronDark);
            k.Can(_static, pot + Vector3.up * 1.0f, new Vector3(1.06f, 0.05f, 1.06f), Color.Lerp(IronDark, IronLight, 0.4f));
            k.Can(_static, pot + Vector3.up * 1.046f, new Vector3(0.94f, 0.014f, 0.94f), Palette.Night);
            k.Can(_static, pot + Vector3.up * 1.054f, new Vector3(0.88f, 0.014f, 0.88f), Color.Lerp(brew, Palette.Night, 0.25f), default, 0.6f);
            for (int side = -1; side <= 1; side += 2)
            {
                k.Ring(_static, pot + new Vector3(side * 0.58f, 0.78f, 0), new Vector3(0.2f, 0.3f, 0.2f), IronLight, new Vector3(90f, 0, 0));
            }

            k.Shadow(_static, pot, 2.2f, 0.55f);
            for (int i = 0; i < 3; i++)
            {
                float a = (i * 120f + 30f) * Mathf.Deg2Rad;
                k.Box(_static, pot + new Vector3(Mathf.Cos(a) * 0.4f, 0.16f, Mathf.Sin(a) * 0.4f), new Vector3(0.08f, 0.32f, 0.08f), IronDark);
            }

            var cauldron = Anchor("Cauldron", pot + Vector3.up * 0.98f);
            FlameAt(pot + new Vector3(0, 0.05f, -0.1f), 0.55f, Palette.Flame, Palette.Ember, true);
            _fx.Bubbles(_live, pot + Vector3.up * 1.0f, Color.Lerp(brew, Color.white, 0.3f), 0.36f, 9f, 0.16f);
            _fx.Smoke(_live, pot + Vector3.up * 1.1f, brew.WithAlpha(0.18f), 0.3f, 3f, 0.7f);
            k.Halo(_static, pot + new Vector3(0, 1.25f, -0.4f), 2f, brew.WithAlpha(0.3f));
            var lamp = k.Lamp(_live, pot + new Vector3(-0.4f, 1.5f, -0.4f), brew, 6f, 1.6f);
            _motion.Flicker(lamp, 0.15f, 5f);
            var warm = k.Lamp(_live, new Vector3(-0.8f, 1.9f, z - 0.6f), Palette.Torch, 4.5f, 1.1f);
            _motion.Flicker(warm, 0.18f, 9f);
            k.Pool(_static, new Vector3(0, 0.02f, z), 3.6f, Palette.Torch.WithAlpha(0.12f));

            return new Result
            {
                CameraPosition = new Vector3(0, 3.7f, z - 2.4f),
                CameraFocus = new Vector3(0.1f, top, z + 0.6f),
                CameraFov = 52f,
                Focus = cauldron,
                Resolve = null,
            };
        }

        // ---------- Rat Hole (Rat Chase) ----------

        private Result RatHole()
        {
            var k = _k;
            // A crumbling wall across the corridor, six burrows in two columns of three.
            var holes = new Vector3[6];
            for (int row = 0; row < 3; row++)
            {
                for (int col = 0; col < 2; col++)
                {
                    holes[row * 2 + col] = new Vector3(col == 0 ? -0.78f : 0.78f, 2.5f - row * 1.02f, WallZ);
                }
            }

            k.Box(_static, new Vector3(0, 1.9f, WallZ + 0.45f), new Vector3(6.2f, 3.8f, 0.5f), _t.Grout);
            const float brickH = 0.34f;
            for (int row = 0; row < 11; row++)
            {
                float y = row * brickH + brickH * 0.5f;
                float x = -3.1f + ((row & 1) == 0 ? 0f : 0.35f);
                while (x < 3.1f)
                {
                    float w = Range(0.55f, 0.8f);
                    var centre = new Vector3(x + w * 0.5f, y, WallZ);
                    x += w;
                    var tone = Color.Lerp(_t.StoneDark, _t.Stone, Range(0f, 0.85f));
                    k.Box(_static, centre, new Vector3(w - 0.05f, brickH - 0.05f, 0.42f + Range(-0.06f, 0.06f)), tone, new Vector3(0, 0, Range(-1.5f, 1.5f)));
                }
            }

            k.Box(_static, new Vector3(0, 3.85f, WallZ - 0.05f), new Vector3(6.2f, 0.3f, 0.6f), Palette.Wood);
            for (int i = 0; i < holes.Length; i++)
            {
                var h = holes[i];
                // A burrow knocked through the wall: a dark throat in two depths, ringed by rough stones that the paws wore smooth.
                k.Can(_static, h + new Vector3(0, 0, -0.215f), new Vector3(0.78f, 0.02f, 0.68f), Color.Lerp(_t.StoneDark, Palette.Night, 0.6f), new Vector3(-90f, 0, 0));
                k.Can(_static, h + new Vector3(0, 0, -0.225f), new Vector3(0.64f, 0.02f, 0.54f), Palette.Night, new Vector3(-90f, 0, 0));
                const int stones = 9;
                for (int r = 0; r < stones; r++)
                {
                    float a = (r + Range(-0.12f, 0.12f)) * Mathf.PI * 2f / stones + i * 0.4f;
                    var p = h + new Vector3(Mathf.Cos(a) * 0.4f, Mathf.Sin(a) * 0.35f, -0.25f);
                    float turn = Mathf.Atan2(Mathf.Cos(a) * 0.35f, -Mathf.Sin(a) * 0.4f) * Mathf.Rad2Deg;
                    var tone = Color.Lerp(_t.StoneLight, Palette.Hex(0xB8A088), Range(0.1f, 0.35f));
                    var size = new Vector3(Range(0.22f, 0.27f), Range(0.12f, 0.17f), Range(0.12f, 0.17f));
                    k.Box(_static, p, size, Color.Lerp(tone, _t.StoneDark, Range(0.3f, 0.62f)), new Vector3(Range(-6f, 6f), Range(-6f, 6f), turn + Range(-6f, 6f)));
                }

                Anchor("Hole" + i, h + new Vector3(0, 0, -0.2f));
            }

            // The burrows stay empty: anything showing in a hole reads as the rat to tap,
            // and only the Gold Rat of the chase may be that.

            // Rubble, straw, a gnawed wedge of cheese and a trail of coins.
            for (int i = 0; i < 8; i++)
            {
                k.Rock(_static, i, new Vector3(Range(-2.4f, 2.4f), 0.08f, WallZ - Range(0.4f, 1.0f)), Vector3.one * Range(0.15f, 0.35f), Color.Lerp(_t.StoneDark, _t.Stone, Range(0f, 1f)), new Vector3(0, Range(0f, 360f), 0));
            }

            for (int i = 0; i < 10; i++)
            {
                k.Box(_static, new Vector3(Range(-1.4f, 1.4f), 0.015f, WallZ - Range(0.3f, 1.2f)), new Vector3(0.03f, 0.02f, Range(0.25f, 0.45f)), Palette.Hex(0xC9A55A), new Vector3(0, Range(0f, 180f), 0));
            }

            k.Solid(_static, WorldMeshes.Wedge, new Vector3(0.55f, 0.0f, WallZ - 0.7f), new Vector3(0.36f, 0.22f, 0.26f), Palette.Gold, new Vector3(0, 30f, 0));
            for (int i = 0; i < 5; i++)
            {
                k.Can(_static, new Vector3(-0.3f + i * 0.28f, 0.012f, WallZ - 0.9f - i * 0.12f), new Vector3(0.14f, 0.012f, 0.14f), Palette.Gold, default, 0.35f);
            }

            var candle = new Vector3(-1.6f, 0, WallZ - 0.55f);
            k.Can(_static, candle + Vector3.up * 0.2f, new Vector3(0.12f, 0.2f, 0.12f), Wax, default, 0.3f);
            k.Can(_static, candle + new Vector3(0.14f, 0.11f, -0.08f), new Vector3(0.1f, 0.11f, 0.1f), Wax, default, 0.3f);
            FlameAt(candle + new Vector3(0.14f, 0.23f, -0.08f), 0.18f, _t.Fire, _t.FireCore, false);
            var lamp = k.Lamp(_live, new Vector3(-0.6f, 1.8f, WallZ - 1.6f), _t.Fire, 6.5f, 1.8f);
            FlameAt(candle + Vector3.up * 0.41f, 0.24f, _t.Fire, _t.FireCore, false, lamp);
            k.Halo(_static, candle + new Vector3(0, 0.62f, 0.2f), 2.2f, _t.Fire.WithAlpha(0.34f));
            k.Pool(_static, candle + new Vector3(0.2f, 0.01f, -0.2f), 2.4f, _t.Fire.WithAlpha(0.2f));
            k.Shadow(_static, new Vector3(0, 0, WallZ - 0.3f), 5f, 0.4f);
            _fx.Motes(_live, new Vector3(0, 1.4f, WallZ - 1.2f), new Vector3(3f, 2.6f, 1.6f), _t.Mote.WithAlpha(0.35f), 6f, 0.05f);

            return new Result
            {
                CameraPosition = new Vector3(0, 1.7f, WallZ - 4.9f),
                CameraFocus = new Vector3(0, 1.48f, WallZ),
                CameraFov = 50f,
                // Both columns of burrows, rims and all, on the narrowest phone.
                CameraAspect = 0.62f,
                Focus = Anchor("Hole2"),
                Resolve = null,
            };
        }

        // ---------- Forge Anvil (Temper) ----------

        private Result Anvil()
        {
            var k = _k;
            const float z = 1.4f;
            var stump = new Vector3(0, 0, z);
            k.Can(_static, stump + Vector3.up * 0.3f, new Vector3(0.95f, 0.3f, 0.95f), Palette.Hex(0x5A3A26));
            k.Can(_static, stump + Vector3.up * 0.605f, new Vector3(0.88f, 0.006f, 0.88f), Palette.Hex(0x9A7552));
            k.Shadow(_static, stump, 2.2f, 0.65f);

            var iron = Palette.Hex(0x3A3740);
            k.Box(_static, new Vector3(0, 0.7f, z), new Vector3(0.62f, 0.18f, 0.44f), iron);
            k.Box(_static, new Vector3(0, 0.88f, z), new Vector3(0.34f, 0.2f, 0.28f), iron);
            k.Box(_static, new Vector3(0, 1.04f, z), new Vector3(1.0f, 0.16f, 0.42f), iron);
            k.Box(_static, new Vector3(0.05f, 1.125f, z), new Vector3(0.86f, 0.012f, 0.38f), IronLight);
            k.Cone(_static, new Vector3(-0.72f, 1.06f, z), new Vector3(0.3f, 0.48f, 0.3f), iron, new Vector3(0, 0, 90f));
            k.Box(_static, new Vector3(0.56f, 1.06f, z), new Vector3(0.14f, 0.12f, 0.3f), iron);

            // The blade on the anvil: hot, cooling, flaring again.
            var bladeColor = Palette.Hex(0xFFB347);
            var blade = k.LiveSolid(_live, MeshFactory.Primitive(PrimitiveType.Cube), new Vector3(0.05f, 1.15f, z - 0.02f), new Vector3(0.82f, 0.03f, 0.12f), bladeColor, new Vector3(0, -6f, 0), 2.5f);
            k.LiveSolid(_live, MeshFactory.Primitive(PrimitiveType.Cube), new Vector3(-0.46f, 1.15f, z - 0.06f), new Vector3(0.18f, 0.035f, 0.05f), Palette.Hex(0x6A3A2A), new Vector3(0, -6f, 0));
            _motion.Heat(blade.GetComponent<Renderer>(), bladeColor, 2.6f, 4.5f, 0f);
            var halo = k.LiveShine(_live, MeshFactory.Quad, new Vector3(0.05f, 1.25f, z - 0.25f), new Vector3(1.2f, 0.5f, 1f), Palette.Flame.WithAlpha(0.45f));
            _motion.Breathe(halo, 0.15f, 1.4f, 0f);
            Anchor("Blade", new Vector3(0.05f, 1.16f, z - 0.02f));
            Anchor("Anvil", new Vector3(0.12f, 1.17f, z - 0.02f));

            // The hammer leans on the stump, head up, ready.
            var hammer = k.Pivot(_live, "HammerPivot", new Vector3(0.62f, 0.02f, z - 0.42f), new Vector3(0, -20f, -16f));
            k.LiveSolid(hammer, MeshFactory.Primitive(PrimitiveType.Cube), new Vector3(0, 0.42f, 0), new Vector3(0.06f, 0.84f, 0.06f), Palette.Wood);
            k.LiveSolid(hammer, MeshFactory.Primitive(PrimitiveType.Cube), new Vector3(0, 0.86f, 0), new Vector3(0.3f, 0.14f, 0.15f), iron);
            k.LiveSolid(hammer, MeshFactory.Primitive(PrimitiveType.Cube), new Vector3(0.16f, 0.86f, 0), new Vector3(0.03f, 0.12f, 0.13f), IronLight);
            var hammerHead = new GameObject("Hammer").transform;
            hammerHead.SetParent(hammer, false);
            hammerHead.localPosition = new Vector3(0, 0.86f, 0);
            _anchors["Hammer"] = hammerHead;

            // The forge behind: a stone hearth full of coals, a hood and a chimney.
            var hearth = new Vector3(0, 0, z + 2.0f);
            k.Box(_static, hearth + Vector3.up * 0.5f, new Vector3(2.4f, 1.0f, 1.1f), Color.Lerp(_t.StoneLight, _t.StoneDark, 0.35f));
            k.Box(_static, hearth + new Vector3(0, 0.06f, -0.1f), new Vector3(2.6f, 0.12f, 1.1f), _t.StoneDark);

            // A kerb of dressed blocks holds the coal bed; the ash door below it shows a red slit.
            for (int i = 0; i < 5; i++)
            {
                k.Box(_static, hearth + new Vector3(-0.98f + i * 0.49f, 1.06f, -0.5f), new Vector3(0.46f, 0.22f, 0.2f), Color.Lerp(_t.StoneLight, _t.StoneDark, Range(0f, 0.4f)));
            }

            for (int side = -1; side <= 1; side += 2)
            {
                k.Box(_static, hearth + new Vector3(side * 1.1f, 1.06f, 0.05f), new Vector3(0.24f, 0.22f, 0.9f), Color.Lerp(_t.StoneLight, _t.StoneDark, 0.2f));
            }

            k.Box(_static, hearth + new Vector3(0, 0.98f, 0.02f), new Vector3(2.0f, 0.1f, 0.86f), Palette.Hex(0x7A2412), default, 0.8f);
            k.Box(_static, hearth + new Vector3(0, 0.48f, -0.55f), new Vector3(0.86f, 0.5f, 0.06f), IronDark);
            k.Box(_static, hearth + new Vector3(0, 0.48f, -0.575f), new Vector3(0.7f, 0.34f, 0.04f), Palette.Night);
            for (int i = 0; i < 3; i++)
            {
                k.Box(_static, hearth + new Vector3(0, 0.38f + i * 0.1f, -0.59f), new Vector3(0.6f, 0.03f, 0.03f), Palette.Flame, default, 0.9f);
            }

            for (int i = 0; i < 22; i++)
            {
                bool hot = i % 3 != 0;
                k.Rock(_static, i, hearth + new Vector3(Range(-0.86f, 0.86f), 1.03f + Range(0f, 0.05f), Range(-0.32f, 0.36f)), Vector3.one * Range(0.14f, 0.24f),
                    hot ? Color.Lerp(Palette.Flame, Palette.Hex(0xC23A12), Range(0f, 0.7f)) : Palette.Hex(0x2A1A20), new Vector3(Range(0f, 360f), Range(0f, 360f), 0));
            }

            // The sooty back of the fire, lit from the coals.
            k.Box(_static, hearth + new Vector3(0, 1.5f, 0.5f), new Vector3(2.3f, 1.1f, 0.1f), Palette.Hex(0x4A2430));
            for (int side = -1; side <= 1; side += 2)
            {
                k.Box(_static, hearth + new Vector3(side * 1.14f, 1.55f, 0.3f), new Vector3(0.18f, 0.9f, 0.3f), Color.Lerp(_t.StoneLight, _t.StoneDark, 0.45f));
            }

            // The hood: plate iron with a riveted lip, so it reads as metal over the fire and not as a hole in the picture.
            var hood = Palette.Hex(0x5A4A58);
            k.Solid(_static, WorldMeshes.Wedge, hearth + new Vector3(0, 2.0f, 0), new Vector3(2.6f, 1.0f, 1.2f), hood);
            k.Box(_static, hearth + new Vector3(0, 2.0f, -0.6f), new Vector3(2.7f, 0.14f, 0.08f), IronLight);
            for (int i = 0; i < 7; i++)
            {
                k.Ball(_static, hearth + new Vector3(-1.2f + i * 0.4f, 2.0f, -0.65f), Vector3.one * 0.07f, Palette.Hex(0x9A93A2));
            }

            k.Box(_static, hearth + new Vector3(0, 3.6f, 0.1f), new Vector3(0.8f, 2.6f, 0.8f), _t.StoneDark);
            FlameAt(hearth + new Vector3(-0.3f, 1.05f, -0.2f), 0.6f, Palette.Flame, Palette.Ember, true);
            FlameAt(hearth + new Vector3(0.35f, 1.05f, -0.1f), 0.5f, Palette.Flame, Palette.Ember, false);
            _fx.Sparks(_live, hearth + new Vector3(0, 1.15f, -0.2f), Palette.Ember, 5f, 0.4f);
            k.Halo(_static, hearth + new Vector3(0, 1.3f, -0.7f), 3.2f, Palette.Flame.WithAlpha(0.32f));
            var forgeLight = k.Lamp(_live, hearth + new Vector3(0, 1.4f, -1.2f), Palette.Flame, 7f, 2.0f);
            _motion.Flicker(forgeLight, 0.22f, 13f);
            var bladeLight = k.Lamp(_live, new Vector3(0.1f, 1.6f, z - 0.4f), Palette.Ember, 3.5f, 1.0f);
            _motion.Flicker(bladeLight, 0.12f, 17f);

            // A quench barrel and a pair of tongs.
            var barrel = new Vector3(-1.25f, 0, z + 0.4f);
            k.Can(_static, barrel + Vector3.up * 0.45f, new Vector3(0.7f, 0.45f, 0.7f), Palette.Wood);
            k.Can(_static, barrel + Vector3.up * 0.2f, new Vector3(0.73f, 0.035f, 0.73f), IronLight);
            k.Can(_static, barrel + Vector3.up * 0.7f, new Vector3(0.73f, 0.035f, 0.73f), IronLight);
            k.Shadow(_static, barrel, 1.4f, 0.5f);
            k.Can(_static, barrel + Vector3.up * 0.9f, new Vector3(0.6f, 0.01f, 0.6f), Palette.Hex(0x1E2A38));
            _fx.Smoke(_live, barrel + Vector3.up * 0.9f, new Color(0.8f, 0.8f, 0.85f, 0.12f), 0.2f, 1.5f, 0.5f);
            k.Box(_static, new Vector3(-0.85f, 0.65f, z - 0.15f), new Vector3(0.04f, 0.04f, 0.6f), IronDark, new Vector3(-40f, 15f, 0));

            k.Pool(_static, new Vector3(0, 0.01f, z + 1.1f), 3.2f, Palette.Flame.WithAlpha(0.16f));
            _fx.Embers(_live, new Vector3(0, 0.6f, z + 1.2f), new Vector3(2.4f, 0.3f, 1.6f), Palette.Flame, 8f);

            return new Result
            {
                CameraPosition = new Vector3(0.9f, 2.9f, z - 3.2f),
                CameraFocus = new Vector3(0, 1.0f, z + 0.7f),
                CameraFov = 50f,
                Focus = Anchor("Anvil"),
                Resolve = (ok, e) => hammer.localRotation = Quaternion.Euler(0, -20f, -16f + Mathf.Sin(e * Mathf.PI) * (ok ? -70f : -25f)),
            };
        }

        // ---------- Gambler's Table (Skull Cups) ----------

        private Result GamblersTable()
        {
            var k = _k;
            const float z = 1.5f;
            const float top = 0.95f;
            var felt = Palette.Hex(0x1E4A45);
            var bone = Palette.Hex(0xE3D8BE);

            // A round table on one fat leg. The middle of the felt is kept bare: the cups play there.
            k.Prism(_static, 20, new Vector3(0, top - 0.05f, z), new Vector3(2.0f, 0.1f, 2.0f), Oak);
            k.Prism(_static, 20, new Vector3(0, top + 0.001f, z), new Vector3(1.86f, 0.012f, 1.86f), Palette.GoldDark);
            k.Prism(_static, 20, new Vector3(0, top + 0.005f, z), new Vector3(1.8f, 0.012f, 1.8f), Color.Lerp(felt, Palette.Night, 0.35f));
            k.Prism(_static, 20, new Vector3(0, top + 0.009f, z), new Vector3(1.6f, 0.012f, 1.6f), felt);
            k.Prism(_static, 20, new Vector3(0, top - 0.13f, z), new Vector3(2.1f, 0.07f, 2.1f), OakDark);
            k.Can(_static, new Vector3(0, 0.44f, z), new Vector3(0.34f, 0.44f, 0.34f), OakDark);
            k.Prism(_static, 8, new Vector3(0, 0.06f, z), new Vector3(1.1f, 0.12f, 1.1f), OakDark);
            k.Shadow(_static, new Vector3(0, 0, z), 4.4f, 0.7f);
            Anchor("Table", new Vector3(0, top + 0.03f, z - 0.15f));

            // The house's side of the table: coin stacks, and a candle at each elbow.
            for (int i = 0; i < 6; i++)
            {
                // Three stacks at each of the dealer's hands; the middle stays clear for his chin.
                int side = i < 3 ? -1 : 1;
                float x = side * (0.5f + (i % 3) * 0.12f);
                int coins = 2 + (i * 3) % 4;
                for (int c = 0; c < coins; c++)
                {
                    k.Can(_static, new Vector3(x + Range(-0.012f, 0.012f), top + 0.022f + c * 0.03f, z + 0.62f - (i % 3) * 0.13f + Range(-0.012f, 0.012f)), new Vector3(0.12f, 0.013f, 0.12f), c % 2 == 0 ? Palette.Gold : Palette.GoldDark, default, 0.35f);
                }
            }

            for (int side = -1; side <= 1; side += 2)
            {
                var candle = new Vector3(side * 0.8f, top, z + 0.12f);
                k.Can(_static, candle + Vector3.up * 0.1f, new Vector3(0.09f, 0.1f, 0.09f), Wax, default, 0.3f);
                FlameAt(candle + Vector3.up * 0.22f, 0.18f, _t.Fire, _t.FireCore, side < 0);
                k.Halo(_static, candle + new Vector3(0, 0.29f, 0.06f), 0.54f, _t.Fire.WithAlpha(0.4f));
                k.Pool(_static, candle + Vector3.up * 0.004f, 1.0f, _t.Fire.WithAlpha(0.3f));
            }

            // The player's side: a pair of dice, and three cards somebody left face down.
            k.Box(_static, new Vector3(0.62f, top + 0.05f, z - 0.48f), Vector3.one * 0.09f, Wax, new Vector3(0, 25f, 0));
            k.Box(_static, new Vector3(0.5f, top + 0.05f, z - 0.58f), Vector3.one * 0.09f, Wax, new Vector3(0, -15f, 0));
            for (int i = 0; i < 2; i++)
            {
                k.Box(_static, new Vector3(-0.62f + i * 0.17f, top + 0.014f, z - 0.44f - i * 0.12f), new Vector3(0.15f, 0.008f, 0.22f), Wax, new Vector3(0, -24f + i * 14f, 0));
                k.Box(_static, new Vector3(-0.62f + i * 0.17f, top + 0.02f, z - 0.44f - i * 0.12f), new Vector3(0.11f, 0.004f, 0.18f), Color.Lerp(_t.Cloth, Palette.Night, 0.3f), new Vector3(0, -24f + i * 14f, 0));
            }

            // The Gambler: a cloaked skeleton in a wide hat, hands on the table's edge.
            // He hunches low over the far rim, chin near the felt, so his hat stays under the room's title.
            var seat = new Vector3(0, -0.3f, z + 1.05f);
            k.Cone(_static, seat + Vector3.up * 0.62f, new Vector3(1.05f, 1.25f, 0.8f), Color.Lerp(_t.Cloth, Palette.Night, 0.45f));
            k.Box(_static, seat + new Vector3(0, 1.06f, -0.12f), new Vector3(0.42f, 0.3f, 0.2f), Color.Lerp(_t.Cloth, Palette.Night, 0.7f));
            for (int i = 0; i < 3; i++)
            {
                k.Box(_static, seat + new Vector3(0, 0.98f + i * 0.08f, -0.23f), new Vector3(0.3f - i * 0.03f, 0.025f, 0.02f), bone);
            }

            for (int side = -1; side <= 1; side += 2)
            {
                // Bony fingers spread on the rim, the wrist lost in a wide sleeve.
                var palm = k.Pivot(_static, "Hand", new Vector3(side * 0.34f, top + 0.045f, z + 0.82f), new Vector3(0, side * -20f, 0));
                k.Box(palm, Vector3.zero, new Vector3(0.12f, 0.05f, 0.1f), bone);
                for (int f = 0; f < 4; f++)
                {
                    k.Box(palm, new Vector3(-0.054f + f * 0.036f, -0.005f, -0.1f - (f == 1 || f == 2 ? 0.015f : 0f)), new Vector3(0.024f, 0.03f, 0.13f), bone, new Vector3(-6f, (f - 1.5f) * 7f, 0));
                }

                k.Box(_static, new Vector3(side * 0.4f, top + 0.1f, z + 0.98f), new Vector3(0.18f, 0.16f, 0.26f), Color.Lerp(_t.Cloth, Palette.Night, 0.35f), new Vector3(20f, side * -12f, 0));
            }

            var neck = k.Pivot(_live, "Neck", seat + new Vector3(0, 1.26f, -0.1f));
            var head = k.Pivot(neck, "Head", Vector3.zero);
            var sphere = MeshFactory.Primitive(PrimitiveType.Sphere);
            var cube = MeshFactory.Primitive(PrimitiveType.Cube);
            var cylinder = MeshFactory.Primitive(PrimitiveType.Cylinder);
            k.LiveSolid(head, sphere, new Vector3(0, 0.22f, 0), new Vector3(0.42f, 0.39f, 0.44f), bone);
            k.LiveSolid(head, cube, new Vector3(0, 0.05f, -0.07f), new Vector3(0.26f, 0.14f, 0.24f), bone);
            k.LiveSolid(head, cylinder, new Vector3(0, 0.4f, 0.02f), new Vector3(0.78f, 0.012f, 0.78f), Palette.Night);
            k.LiveSolid(head, cylinder, new Vector3(0, 0.46f, 0.02f), new Vector3(0.4f, 0.06f, 0.4f), Palette.Night);
            k.LiveSolid(head, cylinder, new Vector3(0, 0.44f, 0.02f), new Vector3(0.42f, 0.02f, 0.42f), Palette.Gold, default, 0.3f);
            for (int side = -1; side <= 1; side += 2)
            {
                k.LiveSolid(head, sphere, new Vector3(side * 0.09f, 0.22f, -0.17f), Vector3.one * 0.12f, Palette.Night);
                var eye = k.Kit.Glow(head, new Vector3(side * 0.09f, 0.22f, -0.21f), Vector3.one * 0.05f, Palette.Gold);
                _motion.Pulse(eye.GetComponent<Renderer>(), Palette.Gold, 0.5f, 1.3f, side * 0.4f);
            }

            _motion.Sway(neck, Vector3.forward, 5f, 0.7f, 0.3f);
            var dealer = Anchor("Dealer", seat + new Vector3(0, 1.5f, -0.3f));

            var lamp = k.Lamp(_live, new Vector3(0, 2.5f, z - 0.4f), Color.Lerp(_t.Fire, Color.white, 0.35f), 6f, 1.3f);
            _motion.Flicker(lamp, 0.08f, 5f);
            k.Pool(_static, new Vector3(0, 0.01f, z), 3.4f, _t.Fire.WithAlpha(0.05f));
            _fx.Motes(_live, new Vector3(0, 1.2f, z + 0.4f), new Vector3(2.4f, 0.5f, 1.6f), _t.Mote.WithAlpha(0.3f), 4f, 0.03f);

            return new Result
            {
                // A wider lens than the other rooms: on a narrow phone the whole felt still fits across the screen.
                CameraPosition = new Vector3(0, 3.9f, z - 2.3f),
                CameraFocus = new Vector3(0, top, z + 0.1f),
                CameraFov = 56f,
                Focus = dealer,
                // The house tips its hat to a winner, and throws its head back at a loser.
                Resolve = (ok, e) => head.localRotation = Quaternion.Euler(Mathf.Sin(e * Mathf.PI) * (ok ? -28f : 22f), 0, ok ? 0f : Mathf.Sin(e * Mathf.PI * 6f) * 6f),
            };
        }

        // ---------- Dart Gallery ----------

        private Result DartGallery()
        {
            var k = _k;
            const float guardY = 1.34f;
            // How far from the guard a dart leaves its slot, so the slots sit where the darts appear.
            const float reach = 1.04f;
            const float slotZ = WallZ - 0.6f;

            // The end wall: big dressed blocks, a dark round niche in the middle for the guard.
            k.Box(_static, new Vector3(0, 1.9f, WallZ + 0.45f), new Vector3(6.2f, 3.8f, 0.5f), _t.Grout);
            const float blockH = 0.62f;
            for (int row = 0; row < 6; row++)
            {
                float y = row * blockH + blockH * 0.5f;
                float x = -3.1f + ((row & 1) == 0 ? 0f : 0.55f);
                while (x < 3.1f)
                {
                    float w = Range(0.95f, 1.3f);
                    var tone = Color.Lerp(_t.StoneDark, _t.Stone, Range(0.1f, 0.8f));
                    k.Box(_static, new Vector3(x + w * 0.5f, y, WallZ), new Vector3(w - 0.06f, blockH - 0.06f, 0.4f + Range(-0.04f, 0.04f)), tone);
                    x += w;
                }
            }

            var niche = new Vector3(0, guardY, WallZ - 0.22f);
            k.Prism(_static, 16, niche + new Vector3(0, 0, 0.03f), new Vector3(1.5f, 0.1f, 1.5f), _t.StoneLight, new Vector3(90f, 0, 0));
            k.Prism(_static, 16, niche + new Vector3(0, 0, -0.01f), new Vector3(1.36f, 0.06f, 1.36f), _t.Trim, new Vector3(90f, 0, 0), 0.2f);
            k.Prism(_static, 16, niche + new Vector3(0, 0, -0.02f), new Vector3(1.28f, 0.06f, 1.28f), Color.Lerp(_t.StoneDark, Palette.Night, 0.5f), new Vector3(90f, 0, 0));
            k.Prism(_static, 16, niche + new Vector3(0, 0, -0.03f), new Vector3(1.12f, 0.06f, 1.12f), Palette.Night, new Vector3(90f, 0, 0));
            var guard = Anchor("Guard", niche + new Vector3(0, 0, -0.1f));

            // Four launchers: a slot in each side pillar, one in the beam overhead, one in the floor plate.
            for (int side = -1; side <= 1; side += 2)
            {
                var pillar = new Vector3(side * (reach + 0.27f), 0, slotZ);
                k.Box(_static, pillar + Vector3.up * 1.7f, new Vector3(0.5f, 3.4f, 0.6f), _t.StoneLight);
                k.Box(_static, pillar + Vector3.up * 0.14f, new Vector3(0.66f, 0.28f, 0.76f), _t.Stone);
                Launcher(pillar + new Vector3(-side * 0.26f, guardY, -0.05f), new Vector3(0.06f, 0.42f, 0.2f));
            }

            var beam = new Vector3(0, guardY + reach + 0.2f, slotZ);
            k.Box(_static, beam, new Vector3(3.4f, 0.34f, 0.5f), Color.Lerp(Oak, Palette.Night, 0.45f));
            k.Box(_static, beam + new Vector3(0, 0.2f, 0), new Vector3(3.5f, 0.08f, 0.56f), Color.Lerp(OakDark, Palette.Night, 0.45f));
            Launcher(beam + new Vector3(0, -0.18f, -0.05f), new Vector3(0.42f, 0.06f, 0.2f));
            var block = new Vector3(0, (guardY - reach) * 0.5f, slotZ);
            k.Box(_static, block, new Vector3(0.9f, guardY - reach, 0.6f), _t.StoneLight);
            k.Box(_static, new Vector3(0, 0.05f, slotZ), new Vector3(1.1f, 0.1f, 0.8f), _t.Stone);
            Launcher(block + new Vector3(0, (guardY - reach) * 0.5f, -0.05f), new Vector3(0.42f, 0.06f, 0.2f));

            // Whoever came before: spent darts in the floor, and one who did not make it.
            for (int i = 0; i < 6; i++)
            {
                // Point in the flagstones, feathers up.
                float x = Range(0.55f, 1.0f) * ((i & 1) == 0 ? -1f : 1f);
                var dart = k.Pivot(_static, "Spent", new Vector3(x, 0, WallZ - Range(1.2f, 2.0f)), new Vector3(Range(-24f, 24f), Range(0f, 180f), Range(-24f, 24f)));
                k.Can(dart, new Vector3(0, 0.12f, 0), new Vector3(0.018f, 0.12f, 0.018f), Palette.Wood);
                k.Cone(dart, new Vector3(0, 0.25f, 0), new Vector3(0.07f, 0.1f, 0.012f), Palette.Cape, new Vector3(180f, 0, 0));
            }

            SkullAt(new Vector3(0.78f, 0.02f, WallZ - 1.0f), 0.22f, -35f);
            k.Box(_static, new Vector3(0.6f, 0.03f, WallZ - 1.2f), new Vector3(0.3f, 0.035f, 0.04f), Palette.Hex(0xE3D8BE), new Vector3(0, 25f, 0));
            k.Box(_static, new Vector3(0.9f, 0.03f, WallZ - 1.25f), new Vector3(0.26f, 0.035f, 0.04f), Palette.Hex(0xE3D8BE), new Vector3(0, -40f, 0));

            // A brazier on each side of the niche.
            for (int side = -1; side <= 1; side += 2)
            {
                var cup = new Vector3(side * 0.86f, guardY + 0.62f, WallZ - 0.36f);
                k.Box(_static, cup + new Vector3(0, -0.08f, 0.09f), new Vector3(0.05f, 0.2f, 0.12f), IronDark);
                k.Cone(_static, cup, new Vector3(0.26f, 0.2f, 0.26f), IronDark, new Vector3(180f, 0, 0));
                FlameAt(cup + Vector3.up * 0.12f, 0.3f, _t.Fire, _t.FireCore, side < 0);
                k.Halo(_static, cup + new Vector3(0, 0.24f, 0.1f), 1.5f, _t.Fire.WithAlpha(0.36f));
            }

            var lamp = k.Lamp(_live, new Vector3(0, guardY + 0.3f, WallZ - 1.6f), Color.Lerp(_t.Accent, Color.white, 0.4f), 6f, 1.5f);
            _motion.Flicker(lamp, 0.08f, 11f);
            k.Pool(_static, new Vector3(0, 0.01f, WallZ - 0.9f), 3f, _t.Fire.WithAlpha(0.07f));
            k.Shadow(_static, new Vector3(0, 0, WallZ - 0.3f), 5f, 0.4f);
            _fx.Motes(_live, new Vector3(0, 1.4f, WallZ - 1.2f), new Vector3(3f, 2.6f, 1.6f), _t.Mote.WithAlpha(0.35f), 6f, 0.05f);

            return new Result
            {
                CameraPosition = new Vector3(0, 1.7f, WallZ - 4.9f),
                CameraFocus = new Vector3(0, 1.48f, WallZ),
                CameraFov = 50f,
                Focus = guard,
                Resolve = null,
            };
        }

        /// <summary>A dart slot: a black mouth in an iron frame.</summary>
        private void Launcher(Vector3 at, Vector3 mouth)
        {
            _k.Box(_static, at, mouth + new Vector3(0.1f, 0.1f, 0.06f), IronLight);
            _k.Box(_static, at + new Vector3(0, 0, -0.04f), mouth + new Vector3(0.01f, 0.01f, 0.02f), Palette.Night);
        }

        // ---------- Sunken Chest (Chain Haul) ----------

        private Result SunkenChest()
        {
            var k = _k;
            const float z = 1.7f;
            const float rim = 0.46f;
            const float well = 0.66f;
            const float drumY = 2.0f;
            var water = Palette.Hex(0x2C8C9A);

            // A round well: a ring of blocks around black water that glows from below.
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI * 2f / 12f;
                var at = new Vector3(Mathf.Sin(a) * (well + 0.14f), rim * 0.5f, z + Mathf.Cos(a) * (well + 0.14f));
                var tone = Color.Lerp(_t.StoneDark, _t.StoneLight, Range(0.25f, 0.9f));
                k.Box(_static, at, new Vector3(0.4f, rim + Range(-0.05f, 0.05f), 0.3f), tone, new Vector3(0, a * Mathf.Rad2Deg, 0));
            }

            k.Can(_static, new Vector3(0, rim - 0.16f, z), new Vector3(well * 2f, 0.01f, well * 2f), Color.Lerp(Palette.Night, water, 0.35f), default, 0.5f);
            k.Halo(_static, new Vector3(0, rim + 0.2f, z - well), 1.7f, water.WithAlpha(0.22f));
            _fx.Bubbles(_live, new Vector3(0, rim - 0.14f, z), Color.Lerp(water, Color.white, 0.45f), well * 0.7f, 3f, 0.09f);
            var glow = k.Lamp(_live, new Vector3(0, rim + 0.5f, z - 0.5f), water, 4.5f, 1.5f);
            _motion.Flicker(glow, 0.12f, 3f);
            var surface = Anchor("Water", new Vector3(0, rim - 0.1f, z - 0.1f));

            // The gantry over it, and the winch drum the chain winds on.
            for (int side = -1; side <= 1; side += 2)
            {
                k.Box(_static, new Vector3(side * 1.02f, 1.25f, z), new Vector3(0.16f, 2.5f, 0.16f), Oak);
                k.Box(_static, new Vector3(side * 1.02f, 0.1f, z), new Vector3(0.34f, 0.2f, 0.5f), OakDark);
                k.Box(_static, new Vector3(side * 0.78f, 2.2f, z), new Vector3(0.09f, 0.7f, 0.09f), OakDark, new Vector3(0, 0, side * 42f));
                k.Box(_static, new Vector3(side * 0.66f, drumY, z), new Vector3(0.06f, 0.5f, 0.16f), IronDark);
            }

            k.Box(_static, new Vector3(0, 2.5f, z), new Vector3(2.5f, 0.18f, 0.22f), OakDark);
            k.Can(_static, new Vector3(0, drumY, z), new Vector3(0.34f, 0.5f, 0.34f), Palette.Wood, new Vector3(0, 0, 90f));
            for (int side = -1; side <= 1; side += 2)
            {
                k.Can(_static, new Vector3(side * 0.5f, drumY, z), new Vector3(0.46f, 0.03f, 0.46f), IronDark, new Vector3(0, 0, 90f));
            }

            for (int i = -2; i <= 2; i++)
            {
                k.Ring(_static, new Vector3(i * 0.07f, drumY, z), new Vector3(0.4f, 0.5f, 0.4f), IronLight, new Vector3(0, 0, 90f));
            }

            // The crank, out to one side.
            k.Can(_static, new Vector3(0.8f, drumY, z), new Vector3(0.05f, 0.16f, 0.05f), IronLight, new Vector3(0, 0, 90f));
            k.Box(_static, new Vector3(0.94f, drumY - 0.16f, z), new Vector3(0.05f, 0.36f, 0.05f), IronLight);
            k.Can(_static, new Vector3(1.03f, drumY - 0.33f, z), new Vector3(0.06f, 0.1f, 0.06f), Palette.Wood, new Vector3(0, 0, 90f));
            Anchor("Winch", new Vector3(0, drumY, z - 0.2f));

            // The chest waits under the floor; a clean haul brings it up on a length of chain.
            // It is built the size the haul draws it, so the one that surfaces is the one that was hauled.
            const float chestScale = 0.55f;
            var chest = k.Pivot(_live, "Sunk", new Vector3(0, -1.2f, z));
            chest.localScale = Vector3.one * chestScale;
            var cube = MeshFactory.Primitive(PrimitiveType.Cube);
            var cylinder = MeshFactory.Primitive(PrimitiveType.Cylinder);
            k.LiveSolid(chest, cube, Vector3.zero, new Vector3(0.7f, 0.4f, 0.46f), Oak);
            k.LiveSolid(chest, cylinder, new Vector3(0, 0.2f, 0), new Vector3(0.46f, 0.35f, 0.46f), Oak, new Vector3(0, 0, 90f));
            for (int side = -1; side <= 1; side += 2)
            {
                k.LiveSolid(chest, cube, new Vector3(side * 0.22f, 0, 0), new Vector3(0.07f, 0.42f, 0.48f), IronDark);
                k.LiveSolid(chest, cylinder, new Vector3(side * 0.22f, 0.2f, 0), new Vector3(0.48f, 0.035f, 0.48f), IronDark, new Vector3(0, 0, 90f));
            }

            k.LiveSolid(chest, cube, new Vector3(0, 0.08f, -0.24f), new Vector3(0.13f, 0.15f, 0.04f), Palette.Gold, default, 0.35f);
            var chain = k.LiveSolid(_live, cylinder, new Vector3(0, drumY, z), Vector3.zero, IronLight);

            // What the last crew left: a bucket, a coil of rope, wet flagstones.
            k.Can(_static, new Vector3(-1.25f, 0.17f, z - 0.75f), new Vector3(0.3f, 0.17f, 0.3f), Palette.Wood);
            k.Ring(_static, new Vector3(-1.25f, 0.3f, z - 0.75f), new Vector3(0.34f, 0.35f, 0.34f), IronDark);
            for (int i = 0; i < 3; i++)
            {
                k.Ring(_static, new Vector3(1.2f, 0.04f + i * 0.05f, z - 0.8f), new Vector3(0.5f - i * 0.05f, 0.5f, 0.5f - i * 0.05f), Palette.Hex(0xB89A6A));
            }

            for (int i = 0; i < 4; i++)
            {
                k.Pool(_static, new Vector3(Range(-1.3f, 1.3f), 0.005f, z - Range(0.9f, 1.5f)), Range(0.5f, 0.9f), water.WithAlpha(0.08f));
            }

            var post = new Vector3(-1.02f, 1.55f, z - 0.12f);
            k.Box(_static, post, new Vector3(0.16f, 0.2f, 0.12f), IronDark);
            FlameAt(post + new Vector3(0, 0.16f, -0.02f), 0.24f, _t.Fire, _t.FireCore, true);
            k.Halo(_static, post + new Vector3(0, 0.25f, -0.12f), 1.1f, _t.Fire.WithAlpha(0.3f));
            k.Shadow(_static, new Vector3(0, 0, z), 3.6f, 0.45f);
            _fx.Motes(_live, new Vector3(0, 1.4f, z - 0.4f), new Vector3(2.6f, 2.4f, 1.6f), _t.Mote.WithAlpha(0.35f), 5f, 0.05f);

            return new Result
            {
                CameraPosition = new Vector3(0, 2.3f, z - 4.6f),
                CameraFocus = new Vector3(0, 1.2f, z),
                CameraFov = 50f,
                Focus = surface,
                Resolve = (ok, e) =>
                {
                    if (!ok) return;
                    // Up out of the water it comes, swinging a little on its chain.
                    float y = Mathf.Lerp(-0.3f, 1.2f, e);
                    chest.localPosition = new Vector3(0, y, z);
                    chest.localRotation = Quaternion.Euler(0, Mathf.Sin(e * Mathf.PI * 2f) * 8f, Mathf.Sin(e * Mathf.PI * 3f) * 5f * (1f - e));
                    float from = y + 0.42f * chestScale;
                    float to = drumY - 0.17f;
                    chain.localPosition = new Vector3(0, (from + to) * 0.5f, z);
                    chain.localScale = new Vector3(0.04f, Mathf.Max(0f, to - from) * 0.5f, 0.04f);
                },
            };
        }

        // ---------- Shared pieces ----------

        private Transform Anchor(string name, Vector3 position)
        {
            var t = new GameObject(name).transform;
            t.SetParent(_live, false);
            t.localPosition = position;
            _anchors[name] = t;
            return t;
        }

        private Transform Anchor(string name) => _anchors.TryGetValue(name, out var t) ? t : null;

        /// <summary>A low round platform that sets a centrepiece apart from the corridor floor.</summary>
        private void Dais(Vector3 at, float radius)
        {
            var foot = Color.Lerp(_t.StoneLight, _t.StoneDark, 0.55f);
            _k.Prism(_static, 12, at + Vector3.up * 0.035f, new Vector3(radius * 2.24f, 0.07f, radius * 2.24f), foot);
            _k.Prism(_static, 12, at + Vector3.up * 0.07f, new Vector3(radius * 2f, 0.14f, radius * 2f), Color.Lerp(_t.StoneLight, _t.StoneDark, 0.15f));
            _k.Prism(_static, 12, at + Vector3.up * 0.145f, new Vector3(radius * 1.9f, 0.012f, radius * 1.9f), Color.Lerp(_t.Stone, _t.StoneDark, 0.3f));
            _k.Prism(_static, 12, at + Vector3.up * 0.147f, new Vector3(radius * 1.62f, 0.014f, radius * 1.62f), Color.Lerp(_t.Trim, _t.StoneDark, 0.45f));
            _k.Prism(_static, 12, at + Vector3.up * 0.149f, new Vector3(radius * 1.56f, 0.016f, radius * 1.56f), Color.Lerp(_t.Stone, _t.StoneDark, 0.18f));
            _k.Shadow(_static, at, radius * 3f, 0.5f);
        }

        /// <summary>Candles at the room's front corners, so it reads as a place someone prepared.</summary>
        private void Corners(Vector3 at)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                var p = at + new Vector3(side * 1.35f, 0, -0.9f);
                _k.Can(_static, p + Vector3.up * 0.18f, new Vector3(0.1f, 0.18f, 0.1f), Wax);
                _k.Can(_static, p + new Vector3(0.12f, 0.11f, 0.08f), new Vector3(0.08f, 0.11f, 0.08f), Wax);
                FlameAt(p + Vector3.up * 0.37f, 0.2f, _t.Fire, _t.FireCore, false);
                FlameAt(p + new Vector3(0.12f, 0.23f, 0.08f), 0.16f, _t.Fire, _t.FireCore, false);
                _k.Halo(_static, p + new Vector3(0, 0.45f, -0.1f), 0.9f, _t.Fire.WithAlpha(0.3f));
            }
        }

        private void FlameAt(Vector3 at, float size, Color outer, Color core, bool light, Light paired = null)
        {
            var pivot = _k.Pivot(_live, "Flame", at);
            _k.Flame(pivot, Vector3.zero, new Vector3(0.45f, 1f, 0.45f) * size, outer);
            _k.Flame(pivot, new Vector3(0, 0.02f * size, 0), new Vector3(0.24f, 0.55f, 0.24f) * size, core);
            var lamp = paired;
            if (lamp == null && light) lamp = _k.Lamp(_live, at + new Vector3(0, 0.4f, -0.3f), outer, 4f + size * 3f, 1.2f);
            _motion.Fire(pivot, lamp, 0.3f, at.x * 3.1f + at.z * 1.7f);
        }

        private void SkullAt(Vector3 at, float size, float yaw)
        {
            var p = _k.Pivot(_static, "Skull", at, new Vector3(0, yaw, 0));
            var bone = Palette.Hex(0xE3D8BE);
            _k.Ball(p, new Vector3(0, size * 0.55f, 0), new Vector3(size, size * 0.92f, size * 1.05f), bone);
            _k.Box(p, new Vector3(0, size * 0.16f, -size * 0.2f), new Vector3(size * 0.62f, size * 0.3f, size * 0.55f), bone);
            _k.Ball(p, new Vector3(-size * 0.2f, size * 0.52f, -size * 0.4f), Vector3.one * size * 0.27f, Palette.Night);
            _k.Ball(p, new Vector3(size * 0.2f, size * 0.52f, -size * 0.4f), Vector3.one * size * 0.27f, Palette.Night);
        }

        private float Range(float min, float max) => min + (max - min) * (float)_random.NextDouble();
    }
}
