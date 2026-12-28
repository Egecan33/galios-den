using System.Collections.Generic;
using GaliosDen.Core.Gear;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.World
{
    /// <summary>The shrine or a pack as a model: what stands still is baked, and what moves in the ceremony is named here.</summary>
    public sealed class TreasureModel
    {
        public Transform Root;

        /// <summary>The pack's lid, turning about its back edge; null for the shrine.</summary>
        public Transform Lid;

        /// <summary>How far the lid opens, in degrees.</summary>
        public float LidOpens;

        /// <summary>Where the gold goes in and the items come out.</summary>
        public Vector3 Mouth;

        /// <summary>Where an item hangs and turns once it is out.</summary>
        public Vector3 Hover;

        /// <summary>The top of the whole model, for framing.</summary>
        public float Height;

        /// <summary>The tongues of the fire in the bowl, the outermost first. Empty for a pack.</summary>
        public readonly List<Renderer> Fire = new List<Renderer>();

        /// <summary>How far in each tongue is: 0 outside, 1 between, 2 the heart.</summary>
        public readonly List<int> FireLayer = new List<int>();

        /// <summary>Small flames that only flicker.</summary>
        public readonly List<Transform> Candles = new List<Transform>();

        /// <summary>The marks that light one step at a time as the light climbs, in pairs, Common's lowest: five steps for the five rarities.</summary>
        public readonly List<Renderer[]> Steps = new List<Renderer[]>();

        /// <summary>The soft light that stands in the arch, or comes out of the open pack.</summary>
        public Renderer Light;
    }

    /// <summary>
    /// The shrine and the four packs of the Armory, built from the same shapes and stones as the rooms below. The Armory
    /// shows their photographs; the ceremony (<see cref="TreasureStage"/>) plays on them.
    /// The shrine is an altar bowl under a round arch, and five marks climb each side of the arch, one for each rarity:
    /// how far the light climbs says what is coming before it comes.
    /// </summary>
    public sealed class TreasureModels
    {
        private static readonly Color Stone = Palette.Hex(0x5E4877);
        private static readonly Color StoneLight = Palette.Hex(0x7A6293);
        private static readonly Color StoneDark = Palette.Hex(0x402E58);
        private static readonly Color Brass = Palette.Hex(0xE0A83C);
        private static readonly Color BrassDark = Palette.Hex(0x9C6A26);
        private static readonly Color Iron = Palette.Hex(0x4E4860);
        private static readonly Color IronLight = Palette.Hex(0x7C7690);
        private static readonly Color Oak = Palette.Hex(0x8A5A3A);
        private static readonly Color OakDark = Palette.Hex(0x5E3A28);
        private static readonly Color Plum = Palette.Hex(0x7A2F63);
        private static readonly Color PlumDark = Palette.Hex(0x50203F);

        /// <summary>A mark nothing has lit yet.</summary>
        public static readonly Color Unlit = Palette.Hex(0x2B2140);

        private static readonly Dictionary<string, Mesh> Models = new Dictionary<string, Mesh>();

        private readonly WorldKit _k;

        public TreasureModels(ModelKit kit)
        {
            _k = new WorldKit(kit);
        }

        /// <summary>A baked model by name, made once and shared by every photograph and ceremony after it.</summary>
        private Transform Still(Transform parent, string name, System.Action<Transform> build, bool shines = false)
        {
            if (!Models.TryGetValue(name, out var mesh) || mesh == null) Models[name] = mesh = _k.Model(name, build);
            var renderer = WorldBaker.Renderer(parent, name, mesh, shines ? _k.Art.toonBaked : _k.Art.Masonry);
            return renderer.transform;
        }

        // ---------- The shrine ----------

        private const float ArchX = 0.92f;
        private const float ArchZ = -0.3f;
        private const float ArchY = 1.78f;
        private const float BowlZ = 0.12f;
        private const float BowlTop = 1.16f;

        public TreasureModel Shrine(Transform parent)
        {
            var root = _k.Pivot(parent, "Shrine", Vector3.zero);
            var model = new TreasureModel
            {
                Root = root,
                Mouth = new Vector3(0f, BowlTop + 0.02f, BowlZ),
                Hover = new Vector3(0f, 1.92f, 0.05f),
                Height = 2.92f,
            };
            Still(root, "GD_ShrineStone", ShrineStone);
            Still(root, "GD_ShrineBrass", ShrineBrass, true);

            // The light in the arch stands behind the fire and the item.
            model.Light = Glow(root, new Vector3(0f, 1.75f, ArchZ - 0.06f), new Vector2(2.5f, 3.1f), Palette.Ember.WithAlpha(0.28f));

            // Five marks up each side: four on the pillar, the fifth is the stone that closes the arch.
            for (int step = 0; step < 4; step++)
            {
                float y = 0.72f + step * 0.3f;
                model.Steps.Add(new[] { Mark(root, new Vector3(-ArchX, y, ArchZ + 0.19f), 0.115f), Mark(root, new Vector3(ArchX, y, ArchZ + 0.19f), 0.115f) });
            }

            model.Steps.Add(new[] { Mark(root, new Vector3(0f, ArchY + 0.93f, ArchZ + 0.27f), 0.21f) });

            // The fire: a tall tongue between two that lean away, a paler one before them, and the heart.
            Tongue(model, 0, new Vector3(0f, 0f, 0f), new Vector3(0.4f, 0.68f, 0.4f), 0f, Palette.Flame);
            Tongue(model, 0, new Vector3(-0.17f, 0f, 0.02f), new Vector3(0.28f, 0.42f, 0.28f), 13f, Palette.Flame);
            Tongue(model, 0, new Vector3(0.18f, 0f, 0.01f), new Vector3(0.26f, 0.48f, 0.26f), -11f, Palette.Flame);
            Tongue(model, 1, new Vector3(-0.03f, 0f, 0.13f), new Vector3(0.27f, 0.44f, 0.27f), 3f, Palette.Torch);
            Tongue(model, 1, new Vector3(0.13f, 0f, 0.12f), new Vector3(0.18f, 0.3f, 0.18f), -8f, Palette.Torch);
            Tongue(model, 2, new Vector3(0.01f, 0f, 0.22f), new Vector3(0.16f, 0.26f, 0.16f), 0f, Palette.Hex(0xFFF1C4));

            for (int i = 0; i < Wax.Length; i++)
            {
                var flame = Flame(root, new Vector3(Wax[i].x, 0.3f + Wax[i].w + 0.03f, Wax[i].y), new Vector3(0.075f, 0.16f, 0.075f), Palette.Torch);
                model.Candles.Add(flame.transform);
            }

            return model;
        }

        private void Tongue(TreasureModel model, int layer, Vector3 at, Vector3 size, float lean, Color colour)
        {
            var tongue = Flame(model.Root, new Vector3(at.x, BowlTop - 0.1f, BowlZ + at.z), size, colour);
            tongue.transform.localEulerAngles = new Vector3(0f, 0f, lean);
            model.Fire.Add(tongue);
            model.FireLayer.Add(layer);
        }

        /// <summary>The candles on the steps: x, z, thickness and height.</summary>
        private static readonly Vector4[] Wax =
        {
            new Vector4(-0.66f, 0.5f, 0.13f, 0.3f), new Vector4(-0.83f, 0.34f, 0.12f, 0.17f), new Vector4(-0.5f, 0.62f, 0.11f, 0.12f),
            new Vector4(0.7f, 0.46f, 0.13f, 0.24f), new Vector4(0.54f, 0.6f, 0.12f, 0.14f),
        };

        private void ShrineStone(Transform t)
        {
            var k = _k;
            // Two steps, eight-sided, a paler lip on each.
            k.Prism(t, 8, new Vector3(0f, 0.07f, 0f), new Vector3(2.75f, 0.14f, 2.1f), StoneDark);
            k.Prism(t, 8, new Vector3(0f, 0.155f, 0f), new Vector3(2.66f, 0.04f, 2.02f), Stone);
            k.Prism(t, 8, new Vector3(0f, 0.22f, 0f), new Vector3(2.25f, 0.12f, 1.62f), StoneDark);
            k.Prism(t, 8, new Vector3(0f, 0.29f, 0f), new Vector3(2.16f, 0.04f, 1.54f), StoneLight);

            // The altar: a waisted stone foot under the bowl.
            k.Solid(t, ShapeMeshes.Lathe("GD_ShrineFoot", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.44f, 0f), new Vector2(0.44f, 0.1f), new Vector2(0.32f, 0.2f), new Vector2(0.25f, 0.42f),
                new Vector2(0.29f, 0.52f), new Vector2(0.4f, 0.6f), new Vector2(0.4f, 0.68f), new Vector2(0f, 0.68f),
            }, 8, true), new Vector3(0f, 0.3f, BowlZ), Vector3.one, Stone, new Vector3(0f, 22.5f, 0f));

            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * ArchX;
                k.Box(t, new Vector3(x, 0.39f, ArchZ), new Vector3(0.48f, 0.18f, 0.44f), StoneDark);
                k.Box(t, new Vector3(x, 0.52f, ArchZ), new Vector3(0.42f, 0.08f, 0.38f), StoneLight);
                // The shaft in three drums that do not quite line up.
                for (int i = 0; i < 3; i++)
                {
                    var tone = Color.Lerp(Stone, i == 1 ? StoneLight : StoneDark, 0.2f);
                    k.Box(t, new Vector3(x + (i - 1) * 0.008f * side, 0.72f + i * 0.34f, ArchZ), new Vector3(0.33f, 0.33f, 0.31f), tone);
                }

                k.Box(t, new Vector3(x, 1.6f, ArchZ), new Vector3(0.4f, 0.07f, 0.37f), StoneDark);
                k.Box(t, new Vector3(x, 1.69f, ArchZ), new Vector3(0.48f, 0.12f, 0.44f), StoneLight);
            }

            // The arch: nine cut stones, alternately light and dark, and a keystone standing proud.
            const int stones = 9;
            for (int i = 0; i < stones; i++)
            {
                float a = Mathf.Lerp(8f, 172f, i / (stones - 1f));
                float r = a * Mathf.Deg2Rad;
                bool key = i == stones / 2;
                var at = new Vector3(Mathf.Cos(r) * ArchX, ArchY + Mathf.Sin(r) * ArchX, ArchZ);
                if (key)
                {
                    k.Box(t, at + new Vector3(0f, 0.05f, 0.02f), new Vector3(0.36f, 0.46f, 0.46f), StoneLight);
                    k.Box(t, at + new Vector3(0f, 0.31f, 0.02f), new Vector3(0.44f, 0.08f, 0.52f), Stone);
                    continue;
                }

                k.Box(t, at, new Vector3(0.29f, 0.32f, 0.33f), (i & 1) == 0 ? Stone : Color.Lerp(Stone, StoneDark, 0.45f), new Vector3(0f, 0f, a - 90f));
            }

            foreach (var c in Wax)
            {
                k.Can(t, new Vector3(c.x, 0.3f + c.w * 0.5f, c.y), new Vector3(c.z, c.w * 0.5f, c.z), Palette.GalioWax, default, 0.12f);
                k.Can(t, new Vector3(c.x, 0.315f, c.y), new Vector3(c.z * 1.7f, 0.015f, c.z * 1.7f), Palette.GalioWax, default, 0.05f);
            }
        }

        private void ShrineBrass(Transform t)
        {
            var k = _k;
            k.Solid(t, ShapeMeshes.Lathe("GD_ShrineBowl", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.2f, 0f), new Vector2(0.4f, 0.05f), new Vector2(0.54f, 0.16f), new Vector2(0.58f, 0.24f),
                new Vector2(0.5f, 0.24f), new Vector2(0.44f, 0.16f), new Vector2(0f, 0.1f),
            }, 14, false), new Vector3(0f, 0.94f, BowlZ), Vector3.one, Brass);
            k.Ring(t, new Vector3(0f, 1.18f, BowlZ), new Vector3(1.14f, 0.5f, 1.14f), Color.Lerp(Brass, Color.white, 0.25f));
            k.Solid(t, ShapeMeshes.Gem, new Vector3(0f, 0.72f, BowlZ + 0.33f), new Vector3(0.2f, 0.24f, 0.09f), Palette.GalioSigil, default, 0.5f);

            // Gold that others left: a few coins on the step.
            for (int i = 0; i < 7; i++)
            {
                float a = i * 2.4f;
                float r = 0.09f + 0.05f * i;
                k.Can(t, new Vector3(0.12f + Mathf.Cos(a) * r, 0.32f + (i % 3) * 0.02f, 0.6f + Mathf.Sin(a) * r * 0.35f), new Vector3(0.13f, 0.012f, 0.13f), Palette.Gold, new Vector3(i % 2 * 9f, a * 30f, 4f), 0.08f);
            }

            for (int side = -1; side <= 1; side += 2)
            {
                k.Box(t, new Vector3(side * ArchX, 1.62f, ArchZ), new Vector3(0.42f, 0.03f, 0.39f), BrassDark);
                k.Box(t, new Vector3(side * ArchX, 0.57f, ArchZ), new Vector3(0.36f, 0.03f, 0.33f), BrassDark);
            }
        }

        // ---------- The packs ----------

        public TreasureModel Pack(Transform parent, PackId id)
        {
            switch (id)
            {
                case PackId.CryptCache:
                    return Chest(parent, "Cache", new Vector3(1.3f, 0.62f, 0.86f), CacheBody, CacheLid, 0.16f, 62f, false);
                case PackId.ForgeCrate:
                    return Chest(parent, "Crate", new Vector3(1.2f, 0.74f, 0.92f), CrateBody, CrateLid, 0.1f, 96f, false);
                case PackId.PlateChest:
                    return Chest(parent, "Plate", new Vector3(1.34f, 0.66f, 0.88f), PlateBody, PlateLid, 0.42f, 98f, true);
                default:
                    return Chest(parent, "Coffer", new Vector3(1.42f, 0.68f, 0.92f), CofferBody, CofferLid, 0.44f, 100f, true);
            }
        }

        private TreasureModel Chest(Transform parent, string name, Vector3 size, System.Action<Transform, Vector3> body, System.Action<Transform, Vector3> lid,
            float lidHeight, float opens, bool shines)
        {
            var root = _k.Pivot(parent, name, Vector3.zero);
            const float foot = 0.18f;
            var model = new TreasureModel
            {
                Root = root,
                Mouth = new Vector3(0f, foot + size.y * 0.8f, 0f),
                Hover = new Vector3(0f, foot + size.y + 0.78f, 0.1f),
                Height = foot + size.y + lidHeight,
                LidOpens = opens,
            };
            Still(root, "GD_PackDais", t =>
            {
                _k.Prism(t, 10, new Vector3(0f, 0.05f, 0f), new Vector3(2.0f, 0.1f, 1.5f), StoneDark);
                _k.Prism(t, 10, new Vector3(0f, 0.14f, 0f), new Vector3(1.82f, 0.08f, 1.34f), Stone);
            });
            var box = _k.Pivot(root, "Body", new Vector3(0f, foot, 0f));
            Still(box, "GD_Pack" + name, t => body(t, size), shines);
            model.Lid = _k.Pivot(root, "Lid", new Vector3(0f, foot + size.y, -size.z * 0.5f));
            Still(model.Lid, "GD_Pack" + name + "Lid", t => lid(t, size), shines);
            model.Light = Glow(root, new Vector3(0f, foot + size.y + 0.35f, 0f), new Vector2(1.9f, 2.1f), Color.clear);
            return model;
        }

        /// <summary>Four walls and a floor, open at the top and dark inside.</summary>
        private void Tub(Transform t, Vector3 s, Color wall, float thick)
        {
            var k = _k;
            k.Box(t, new Vector3(0f, s.y * 0.5f, s.z * 0.5f - thick * 0.5f), new Vector3(s.x, s.y, thick), wall);
            k.Box(t, new Vector3(0f, s.y * 0.5f, -s.z * 0.5f + thick * 0.5f), new Vector3(s.x, s.y, thick), wall);
            for (int side = -1; side <= 1; side += 2)
                k.Box(t, new Vector3(side * (s.x - thick) * 0.5f, s.y * 0.5f, 0f), new Vector3(thick, s.y, s.z - thick * 2f), wall);
            k.Box(t, new Vector3(0f, s.y * 0.3f, 0f), new Vector3(s.x - thick, s.y * 0.6f, s.z - thick), Palette.Night);
        }

        // The Crypt Cache: a small stone coffer with moss on it and a teal mark, its slab pushed aside.
        private void CacheBody(Transform t, Vector3 s)
        {
            var k = _k;
            Tub(t, s, Stone, 0.14f);
            for (int side = -1; side <= 1; side += 2)
            {
                k.Box(t, new Vector3(side * (s.x * 0.5f - 0.06f), s.y * 0.5f, s.z * 0.5f), new Vector3(0.16f, s.y + 0.02f, 0.08f), StoneLight);
                k.Box(t, new Vector3(side * 0.3f, s.y * 0.5f, s.z * 0.5f + 0.005f), new Vector3(0.32f, s.y * 0.6f, 0.03f), StoneDark);
                k.Rock(t, 2 + side, new Vector3(side * 0.62f, 0.03f, s.z * 0.5f + 0.06f), new Vector3(0.22f, 0.12f, 0.18f), Palette.Moss);
            }

            k.Box(t, new Vector3(0f, 0.05f, 0f), new Vector3(s.x + 0.08f, 0.1f, s.z + 0.08f), StoneDark);
            k.Rock(t, 1, new Vector3(-0.55f, s.y * 0.72f, s.z * 0.5f + 0.02f), new Vector3(0.24f, 0.16f, 0.08f), Palette.Moss);
            k.Solid(t, ShapeMeshes.Gem, new Vector3(0f, s.y * 0.5f, s.z * 0.5f + 0.04f), new Vector3(0.2f, 0.28f, 0.1f), Palette.GalioSigil, default, 0.6f);
        }

        private void CacheLid(Transform t, Vector3 s)
        {
            var k = _k;
            k.Box(t, new Vector3(0f, 0.05f, s.z * 0.5f), new Vector3(s.x + 0.1f, 0.1f, s.z + 0.1f), StoneLight);
            k.Box(t, new Vector3(0f, 0.125f, s.z * 0.5f), new Vector3(s.x - 0.12f, 0.06f, s.z - 0.12f), Stone);
            k.Box(t, new Vector3(0f, 0.165f, s.z * 0.5f), new Vector3(0.12f, 0.04f, s.z - 0.3f), StoneLight);
            k.Box(t, new Vector3(0f, 0.165f, s.z * 0.6f), new Vector3(0.5f, 0.04f, 0.12f), StoneLight);
            k.Rock(t, 3, new Vector3(0.5f, 0.12f, 0.16f), new Vector3(0.34f, 0.09f, 0.28f), Palette.Moss);
        }

        // The Forge Crate: oak boards in an iron cage, the smith's fire still between them.
        private void CrateBody(Transform t, Vector3 s)
        {
            var k = _k;
            Tub(t, s, OakDark, 0.1f);
            for (int i = 0; i < 3; i++)
            {
                float y = s.y * (0.2f + i * 0.3f);
                k.Box(t, new Vector3(0f, y, s.z * 0.5f + 0.01f), new Vector3(s.x - 0.1f, s.y * 0.25f, 0.04f), Color.Lerp(Oak, OakDark, i * 0.22f));
                if (i < 2) k.Box(t, new Vector3(0f, y + s.y * 0.15f, s.z * 0.5f + 0.004f), new Vector3(s.x - 0.16f, 0.025f, 0.03f), Palette.Flame, default, 1.2f);
            }

            for (int x = -1; x <= 1; x += 2)
            {
                for (int z = -1; z <= 1; z += 2)
                    k.Box(t, new Vector3(x * s.x * 0.5f, s.y * 0.5f, z * s.z * 0.5f), new Vector3(0.13f, s.y + 0.02f, 0.13f), Iron);
                k.Box(t, new Vector3(x * 0.3f, s.y * 0.5f, s.z * 0.5f + 0.035f), new Vector3(0.1f, s.y, 0.03f), IronLight);
            }

            // The smith's mark: a hammer on a round plate.
            k.Can(t, new Vector3(0f, s.y * 0.5f, s.z * 0.5f + 0.05f), new Vector3(0.38f, 0.03f, 0.38f), Iron, new Vector3(90f, 0f, 0f));
            k.Box(t, new Vector3(0f, s.y * 0.5f + 0.08f, s.z * 0.5f + 0.09f), new Vector3(0.24f, 0.1f, 0.05f), Palette.Torch, new Vector3(0f, 0f, 14f), 0.35f);
            k.Box(t, new Vector3(0.02f, s.y * 0.5f - 0.06f, s.z * 0.5f + 0.085f), new Vector3(0.055f, 0.2f, 0.04f), Oak, new Vector3(0f, 0f, 14f));
        }

        private void CrateLid(Transform t, Vector3 s)
        {
            var k = _k;
            for (int i = 0; i < 4; i++)
                k.Box(t, new Vector3(0f, 0.045f, s.z * (0.125f + i * 0.25f)), new Vector3(s.x + 0.04f, 0.09f, s.z * 0.235f), Color.Lerp(Oak, OakDark, (i & 1) * 0.3f));
            for (int side = -1; side <= 1; side += 2)
                k.Box(t, new Vector3(side * 0.42f, 0.1f, s.z * 0.5f), new Vector3(0.12f, 0.04f, s.z + 0.06f), Iron);
            k.Ring(t, new Vector3(0f, 0.11f, s.z * 0.5f), new Vector3(0.26f, 0.26f, 0.26f), IronLight);
        }

        // The Plate Chest: riveted steel over blue, a shield on its front.
        private void PlateBody(Transform t, Vector3 s)
        {
            var k = _k;
            var steel = Palette.Hex(0xAAB4C6);
            var blue = Palette.Hex(0x3C5A8E);
            Tub(t, s, blue, 0.1f);
            k.Box(t, new Vector3(0f, 0.06f, 0f), new Vector3(s.x + 0.06f, 0.12f, s.z + 0.06f), steel);
            k.Box(t, new Vector3(0f, s.y - 0.05f, s.z * 0.5f), new Vector3(s.x + 0.04f, 0.1f, 0.06f), steel);
            for (int side = -1; side <= 1; side += 2)
            {
                k.Box(t, new Vector3(side * (s.x * 0.5f - 0.04f), s.y * 0.5f, 0f), new Vector3(0.16f, s.y, s.z + 0.05f), steel);
                for (int i = 0; i < 3; i++) k.Ball(t, new Vector3(side * (s.x * 0.5f - 0.04f), 0.14f + i * 0.2f, s.z * 0.5f + 0.03f), Vector3.one * 0.065f, Palette.Steel);
            }

            k.Solid(t, ShapeMeshes.Slab("GD_ChestShield", new[]
            {
                new Vector2(-0.5f, 0.5f), new Vector2(0f, 0.58f), new Vector2(0.5f, 0.5f), new Vector2(0.46f, -0.05f), new Vector2(0f, -0.6f), new Vector2(-0.46f, -0.05f),
            }), new Vector3(0f, s.y * 0.56f, s.z * 0.5f + 0.06f), new Vector3(0.42f, 0.44f, 0.07f), Brass);
            k.Solid(t, ShapeMeshes.Gem, new Vector3(0f, s.y * 0.6f, s.z * 0.5f + 0.1f), new Vector3(0.14f, 0.18f, 0.08f), Palette.Hex(0x6FB4FF), default, 0.4f);
        }

        private void PlateLid(Transform t, Vector3 s) => Dome(t, s, Palette.Hex(0x3C5A8E), Palette.Hex(0xAAB4C6), 0.36f);

        // The Royal Coffer: plum lacquer and gold, stones along its band, a crown on the lid.
        private void CofferBody(Transform t, Vector3 s)
        {
            var k = _k;
            Tub(t, s, Plum, 0.1f);
            k.Box(t, new Vector3(0f, 0.07f, 0f), new Vector3(s.x + 0.08f, 0.14f, s.z + 0.08f), Brass);
            k.Box(t, new Vector3(0f, s.y - 0.05f, s.z * 0.5f), new Vector3(s.x + 0.05f, 0.1f, 0.07f), Brass);
            for (int side = -1; side <= 1; side += 2)
            {
                k.Box(t, new Vector3(side * (s.x * 0.5f - 0.03f), s.y * 0.5f, 0f), new Vector3(0.14f, s.y, s.z + 0.06f), Brass);
                k.Box(t, new Vector3(side * 0.33f, s.y * 0.5f, s.z * 0.5f), new Vector3(0.4f, s.y * 0.5f, 0.03f), PlumDark);
                k.Solid(t, ShapeMeshes.Gem, new Vector3(side * 0.33f, s.y * 0.5f, s.z * 0.5f + 0.03f), new Vector3(0.13f, 0.18f, 0.08f), side < 0 ? Palette.GalioSigil : Palette.Health, default, 0.45f);
                k.Ball(t, new Vector3(side * s.x * 0.48f, 0f, s.z * 0.46f), new Vector3(0.18f, 0.2f, 0.18f), BrassDark);
            }

            k.Can(t, new Vector3(0f, s.y * 0.62f, s.z * 0.5f + 0.03f), new Vector3(0.34f, 0.035f, 0.34f), Brass, new Vector3(90f, 0f, 0f));
            k.Ball(t, new Vector3(0f, s.y * 0.66f, s.z * 0.5f + 0.07f), Vector3.one * 0.08f, Palette.Night);
            k.Box(t, new Vector3(0f, s.y * 0.58f, s.z * 0.5f + 0.07f), new Vector3(0.04f, 0.1f, 0.03f), Palette.Night);
        }

        private void CofferLid(Transform t, Vector3 s)
        {
            var k = _k;
            Dome(t, s, Plum, Brass, 0.38f);
            float top = 0.38f;
            k.Can(t, new Vector3(0f, top + 0.02f, s.z * 0.5f), new Vector3(0.36f, 0.04f, 0.36f), Brass);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                var at = new Vector3(Mathf.Cos(a) * 0.15f, top + 0.12f, s.z * 0.5f + Mathf.Sin(a) * 0.15f);
                k.Cone(t, at, new Vector3(0.09f, 0.16f, 0.09f), Brass);
                k.Ball(t, at + Vector3.up * 0.09f, Vector3.one * 0.05f, i % 2 == 0 ? Palette.Health : Palette.Steel);
            }
        }

        /// <summary>A barrel lid with three bands, hinged at its back edge.</summary>
        private void Dome(Transform t, Vector3 s, Color skin, Color band, float height)
        {
            var k = _k;
            // Half a many-sided barrel: the lower half would show when the lid stands open, so it is closed with a dark board.
            const int staves = 7;
            float rz = s.z * 0.5f;
            for (int i = 0; i < staves; i++)
            {
                float a = (i + 0.5f) * Mathf.PI / staves;
                float wide = Mathf.PI * (rz + height) * 0.5f / staves * 1.12f;
                var at = new Vector3(0f, Mathf.Sin(a) * (height - 0.05f), rz + Mathf.Cos(a) * (rz - 0.05f));
                float tilt = Mathf.Atan2(Mathf.Sin(a) / height, Mathf.Cos(a) / rz) * Mathf.Rad2Deg;
                k.Box(t, at, new Vector3(s.x, 0.1f, wide), Color.Lerp(skin, Color.black, (i & 1) * 0.1f), new Vector3(90f - tilt, 0f, 0f));
                for (int b = -1; b <= 1; b++)
                    k.Box(t, at + new Vector3(b * (s.x * 0.5f - 0.04f), Mathf.Sin(a) * 0.012f, Mathf.Cos(a) * 0.012f), new Vector3(0.15f, 0.12f, wide * 1.04f), band, new Vector3(90f - tilt, 0f, 0f));
            }

            for (int side = -1; side <= 1; side += 2)
                k.Can(t, new Vector3(side * (s.x * 0.5f - 0.05f), 0f, rz), new Vector3(s.z * 0.96f, 0.045f, height * 1.9f), skin, new Vector3(0f, 0f, 90f));
            k.Box(t, new Vector3(0f, 0.01f, rz), new Vector3(s.x - 0.06f, 0.05f, s.z - 0.04f), Palette.Night);
            k.Box(t, new Vector3(0f, 0.03f, s.z + 0.02f), new Vector3(0.18f, 0.16f, 0.06f), band);
        }

        // ---------- Small things ----------

        /// <summary>One gold coin, a fifth of a unit across, lying flat.</summary>
        public Transform Coin(Transform parent) => Still(parent, "GD_TreasureCoin", t =>
        {
            _k.Prism(t, 12, Vector3.zero, new Vector3(0.2f, 0.035f, 0.2f), Palette.Gold, default, 0.15f);
            _k.Prism(t, 12, Vector3.zero, new Vector3(0.14f, 0.045f, 0.14f), BrassDark);
            _k.Prism(t, 4, Vector3.zero, new Vector3(0.09f, 0.055f, 0.09f), Palette.Gold, default, 0.15f);
        }, true);

        /// <summary>One shard of a broken copy.</summary>
        public Transform Shard(Transform parent) =>
            Still(parent, "GD_TreasureShard", t => _k.Solid(t, ShapeMeshes.Shard, Vector3.zero, Vector3.one, Palette.GalioSigil, default, 0.7f), true);

        /// <summary>A soft patch of light facing the front.</summary>
        public Renderer Glow(Transform parent, Vector3 at, Vector2 size, Color colour)
        {
            var t = _k.LiveShine(parent, MeshFactory.Quad, at, new Vector3(size.x, size.y, 1f), colour);
            return t.GetComponent<Renderer>();
        }

        public void Tint(Renderer renderer, Color colour) => _k.Tint(renderer, colour);

        private Renderer Mark(Transform parent, Vector3 at, float size)
        {
            // Unlit, so a lit mark burns in its own colour whatever the light.
            var t = _k.Kit.Glow(parent, at, new Vector3(size, size, size * 0.45f), Unlit, PrimitiveType.Cube);
            t.localEulerAngles = new Vector3(0f, 0f, 45f);
            return t.GetComponent<Renderer>();
        }

        private Renderer Flame(Transform parent, Vector3 at, Vector3 size, Color colour) => _k.Flame(parent, at, size, colour).GetComponent<Renderer>();
    }
}
