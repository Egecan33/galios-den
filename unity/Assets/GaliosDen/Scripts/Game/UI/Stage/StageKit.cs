using System.Collections.Generic;
using GaliosDen.Core.Combat;
using GaliosDen.Core.Gear;
using GaliosDen.Core.Lineage;
using GaliosDen.Game.Art;
using GaliosDen.Game.Characters;
using UnityEngine;

namespace GaliosDen.Game.UI
{
    /// <summary>
    /// The props the stage scenes share: skies, stones, trees, candles, gold.
    /// Everything still goes under <see cref="Still"/> and is baked by
    /// <see cref="Finish"/>; what moves goes under <see cref="Live"/>.
    /// Metres, y up, the camera looks along +z.
    /// </summary>
    public sealed class StageKit
    {
        public static readonly Color Rock = Palette.Hex(0x5C5470);
        public static readonly Color RockLight = Palette.Hex(0x80748F);
        public static readonly Color RockDark = Palette.Hex(0x3C344E);
        public static readonly Color Wood = Palette.Hex(0x7A5240);
        public static readonly Color WoodDark = Palette.Hex(0x4C3230);
        public static readonly Color WoodLight = Palette.Hex(0xA87650);
        public static readonly Color Iron = Palette.Hex(0x6E6880);
        public static readonly Color Wax = Palette.Hex(0xF2DDB8);
        public static readonly Color Cloth = Palette.Hex(0xE8DCC2);

        public StageKit(SceneStage stage)
        {
            Stage = stage;
            K = stage.Kit;
            Still = K.Pivot(stage.Root, "Still", Vector3.zero);
            Live = K.Pivot(stage.Root, "Live", Vector3.zero);
        }

        public SceneStage Stage { get; }

        public WorldKit K { get; }

        public Transform Still { get; }

        public Transform Live { get; }

        /// <summary>Bakes the still parts and puts the whole scene on the stage's layer.</summary>
        public void Finish()
        {
            Stage.Bake(Still);
            Stage.Adopt(Stage.Root);
        }

        // ---------- Air ----------

        /// <summary>A curved band of sky from the horizon up; heights in metres at <paramref name="far"/> metres away.</summary>
        public void Sky(float far, float[] heights, Color[] colors)
        {
            var b = new WorldMeshBuilder();
            const int columns = 12;
            const float arc = 130f;
            for (int c = 0; c < columns; c++)
            {
                float a0 = (-arc * 0.5f + arc * c / columns) * Mathf.Deg2Rad;
                float a1 = (-arc * 0.5f + arc * (c + 1) / columns) * Mathf.Deg2Rad;
                var d0 = new Vector3(Mathf.Sin(a0), 0, Mathf.Cos(a0)) * far;
                var d1 = new Vector3(Mathf.Sin(a1), 0, Mathf.Cos(a1)) * far;
                for (int r = 0; r < heights.Length - 1; r++)
                {
                    var lo = Vector3.up * heights[r];
                    var hi = Vector3.up * heights[r + 1];
                    b.Quad(d0 + lo, d0 + hi, d1 + hi, d1 + lo, colors[r], colors[r + 1], colors[r + 1], colors[r]);
                }
            }

            var mesh = b.ToMesh("GD_StageSky");
            var sky = K.LiveHaze(Live, mesh, Vector3.zero, Vector3.one, Color.white);
            sky.gameObject.AddComponent<StageMesh>().Mesh = mesh;
            var renderer = sky.GetComponent<Renderer>();
            renderer.sortingOrder = -10; // behind every other soft thing, whatever its size
        }

        /// <summary>A disc in the sky with a wide soft light round it: the moon, or the sun coming up.</summary>
        public void Disc(Vector3 at, float size, Color color, float glow = 0.35f)
        {
            K.Kit.Glow(Live, at, new Vector3(size, size, 0.1f), color);
            var halo = K.LiveShine(Live, MeshFactory.Quad, at + new Vector3(0, 0, -0.2f), Vector3.one * size * 5f, color.WithAlpha(glow));
            Stage.Moves.Pulse(halo.GetComponent<Renderer>(), color.WithAlpha(glow), 0.06f, 0.7f, at.x);
            K.Shine(Still, MeshFactory.Quad, at + new Vector3(0, 0, -0.3f), Vector3.one * size * 1.8f, color.WithAlpha(glow * 0.6f));
        }

        public void Stars(int count, Vector3 centre, Vector2 spread, int seed)
        {
            var random = new System.Random(seed);
            for (int i = 0; i < count; i++)
            {
                var at = centre + new Vector3(((float)random.NextDouble() - 0.5f) * spread.x, (float)random.NextDouble() * spread.y, 0f);
                float size = 0.16f + (float)random.NextDouble() * 0.26f;
                if (i % 4 != 0)
                {
                    K.Shine(Still, MeshFactory.Quad, at, Vector3.one * size, Color.white.WithAlpha(0.75f));
                    continue;
                }

                var star = K.LiveShine(Live, MeshFactory.Quad, at, Vector3.one * size * 1.4f, Color.white.WithAlpha(0.8f));
                Stage.Moves.Pulse(star.GetComponent<Renderer>(), Color.white.WithAlpha(0.8f), 0.7f, 1.2f + i * 0.13f, i);
            }
        }

        /// <summary>Mist lying along the ground: a few wide soft discs that breathe.</summary>
        public void Mist(Vector3 at, Vector2 size, Color color, int layers = 2)
        {
            for (int i = 0; i < layers; i++)
            {
                var disc = K.LiveHaze(Live, MeshFactory.Quad, at + new Vector3((i - (layers - 1) * 0.5f) * size.x * 0.35f, i * size.y * 0.08f, i * 0.4f), new Vector3(size.x, size.y, 1f), color);
                Stage.Moves.Bob(disc, size.y * 0.05f, 0.35f + i * 0.12f, i * 2f);
                Stage.Moves.Breathe(disc, 0.05f, 0.5f + i * 0.17f, i * 1.7f);
            }
        }

        // ---------- Ground and stone ----------

        public static readonly Mesh[] None = new Mesh[0];

        /// <summary>Irregular paving in rows, a few stones sunk or gone.</summary>
        public void Flags(Transform parent, Vector3 centre, int across, int deep, float size, Color a, Color b, int seed)
        {
            var random = new System.Random(seed);
            for (int z = 0; z < deep; z++)
            {
                float shift = (z % 2) * size * 0.5f;
                for (int x = 0; x < across; x++)
                {
                    float jx = ((float)random.NextDouble() - 0.5f) * size * 0.08f;
                    float dip = (float)random.NextDouble() * 0.045f;
                    float width = size * (0.93f + (float)random.NextDouble() * 0.05f);
                    var at = centre + new Vector3((x - (across - 1) * 0.5f) * size + shift + jx, -0.06f - dip, (z - (deep - 1) * 0.5f) * size);
                    K.Solid(parent, GalioShapes.Block, at, new Vector3(width, 0.14f, size * 0.95f), Color.Lerp(a, b, (float)random.NextDouble()),
                        new Vector3(((float)random.NextDouble() - 0.5f) * 2.4f, 0f, ((float)random.NextDouble() - 0.5f) * 2.4f));
                }
            }
        }

        /// <summary>A heap of field stones, longest along z: a cairn.</summary>
        public void Cairn(Transform parent, Vector3 at, Vector3 size, Color a, Color b, int count, int seed)
        {
            var random = new System.Random(seed);
            for (int i = 0; i < count; i++)
            {
                float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                float r = Mathf.Sqrt((float)random.NextDouble());
                float x = Mathf.Cos(angle) * r, z = Mathf.Sin(angle) * r;
                float up = Mathf.Sqrt(Mathf.Max(0f, 1f - r * r));
                float s = Mathf.Lerp(0.34f, 0.2f, (float)random.NextDouble()) * Mathf.Min(size.x, size.z);
                K.Rock(parent, random.Next(6), at + new Vector3(x * size.x * 0.5f, up * size.y * 0.8f, z * size.z * 0.5f), new Vector3(s * 1.15f, s * 0.8f, s),
                    Color.Lerp(a, b, (float)random.NextDouble()), new Vector3((float)random.NextDouble() * 40f, (float)random.NextDouble() * 360f, (float)random.NextDouble() * 40f));
            }
        }

        public void Tuft(Transform parent, Vector3 at, float height, Color color, int blades = 4)
        {
            for (int b = 0; b < blades; b++)
            {
                float side = b - (blades - 1) * 0.5f;
                K.Cone(parent, at + new Vector3(side * height * 0.22f, height * 0.45f, (b & 1) * height * 0.2f), new Vector3(height * 0.2f, height * (1f - Mathf.Abs(side) * 0.12f), height * 0.2f),
                    Color.Lerp(color, Color.black, (b & 1) * 0.12f), new Vector3((b & 1) * 10f, 0, -side * 16f));
            }
        }

        /// <summary>A fir: a trunk and three skirts, each lighter than the one under it.</summary>
        public void Fir(Transform parent, Vector3 at, float height, Color color, Color light)
        {
            K.Can(parent, at + Vector3.up * height * 0.12f, new Vector3(height * 0.07f, height * 0.12f, height * 0.07f), WoodDark);
            for (int t = 0; t < 3; t++)
            {
                float w = height * (0.5f - t * 0.12f);
                K.Solid(parent, MeshFactory.Cone, at + Vector3.up * (height * (0.4f + t * 0.24f)), new Vector3(w, height * 0.42f, w), Color.Lerp(color, light, t * 0.4f), new Vector3(0, at.x * 57f + t * 40f, 0));
            }
        }

        // ---------- Fire ----------

        /// <summary>A flame of two tongues, one inside the other, with its light; the glow behind it bakes.</summary>
        public Light Flame(Vector3 at, float size, float range, float intensity, Color? tint = null)
        {
            var outer = tint ?? Palette.Flame;
            var inner = Color.Lerp(outer, Palette.Hex(0xFFF0B0), 0.7f);
            Light light = range > 0f ? K.Lamp(Live, at + new Vector3(0, size * 1.2f, -size), Color.Lerp(outer, Palette.Torch, 0.5f), range, intensity) : null;
            var a = K.Flame(Live, at, new Vector3(size * 0.62f, size * 1.25f, size * 0.62f), outer);
            var b = K.Flame(Live, at + new Vector3(0, size * 0.04f, -size * 0.12f), new Vector3(size * 0.36f, size * 0.8f, size * 0.36f), inner);
            Stage.Moves.Fire(a, light, 0.22f, at.x * 3f + at.z);
            Stage.Moves.Fire(b, null, 0.3f, at.x * 5f + 7f);
            var halo = K.LiveShine(Live, MeshFactory.Quad, at + new Vector3(0, size * 0.6f, -size * 0.5f), Vector3.one * size * 5f, outer.WithAlpha(0.32f));
            Stage.Moves.Pulse(halo.GetComponent<Renderer>(), outer.WithAlpha(0.32f), 0.16f, 5f, at.x * 9f);
            return light;
        }

        /// <summary>A wax candle with its puddle, burnt down on one side.</summary>
        public void Candle(Transform parent, Vector3 at, float height, float width, bool lit, float range = 0f, float intensity = 0f)
        {
            K.Can(parent, at + Vector3.up * 0.012f, new Vector3(width * 2.1f, 0.014f, width * 1.8f), Color.Lerp(Wax, Color.black, 0.1f));
            K.Can(parent, at + Vector3.up * height * 0.5f, new Vector3(width, height * 0.5f, width), Wax, default, lit ? 0.16f : 0f);
            K.Can(parent, at + new Vector3(width * 0.36f, height * 0.36f, -width * 0.3f), new Vector3(width * 0.34f, height * 0.3f, width * 0.34f), Color.Lerp(Wax, Color.white, 0.2f), new Vector3(0, 0, 4f));
            K.Ball(parent, at + new Vector3(0f, height, 0f), new Vector3(width * 1.02f, width * 0.3f, width * 1.02f), Color.Lerp(Wax, Palette.Torch, lit ? 0.35f : 0f), default, lit ? 0.5f : 0f);
            K.Can(parent, at + Vector3.up * (height + width * 0.24f), new Vector3(width * 0.12f, width * 0.22f, width * 0.12f), Palette.Hex(0x2A1C1A));
            if (lit) Flame(at + Vector3.up * (height + width * 0.3f), width * 1.05f, range, intensity);
        }

        /// <summary>An iron lantern with lit glass; hang it or stand it (its foot is at <paramref name="at"/>).</summary>
        public void Lantern(Transform parent, Vector3 at, float size, Color light, float range = 0f, float intensity = 0f)
        {
            K.Solid(parent, GalioShapes.Cuff, at + Vector3.up * size * 0.08f, new Vector3(size * 0.72f, size * 0.16f, size * 0.72f), Palette.GalioIron);
            K.Prism(parent, 6, at + Vector3.up * size * 0.5f, new Vector3(size * 0.5f, size * 0.7f, size * 0.5f), light, default, 0.8f);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                K.Box(parent, at + new Vector3(Mathf.Cos(a) * size * 0.27f, size * 0.5f, Mathf.Sin(a) * size * 0.27f), new Vector3(size * 0.05f, size * 0.72f, size * 0.05f), Palette.GalioIron, new Vector3(0, -a * Mathf.Rad2Deg, 0));
            }

            K.Cone(parent, at + Vector3.up * size * 1.0f, new Vector3(size * 0.8f, size * 0.32f, size * 0.8f), Palette.GalioIron);
            K.Solid(parent, MeshFactory.Torus, at + Vector3.up * size * 1.24f, new Vector3(size * 0.24f, size * 0.24f, size * 0.24f), Palette.GalioIron, new Vector3(90, 0, 0));
            var halo = K.LiveShine(Live, MeshFactory.Quad, parent.TransformPoint(at + new Vector3(0, size * 0.5f, 0)) - Live.position + new Vector3(0, 0, -size * 0.5f), Vector3.one * size * 3.4f, light.WithAlpha(0.42f));
            Stage.Moves.Pulse(halo.GetComponent<Renderer>(), light.WithAlpha(0.42f), 0.1f, 2.1f, at.x * 7f);
            if (range <= 0f) return;
            var lamp = K.Lamp(Live, parent.TransformPoint(at + new Vector3(0, size * 0.5f, -size * 0.6f)) - Live.position, light, range, intensity);
            Stage.Moves.Flicker(lamp, 0.08f, at.x * 3f);
        }

        // ---------- Things ----------

        /// <summary>One coin lying or leaning.</summary>
        public void Coin(Transform parent, Vector3 at, float size, Vector3 euler)
        {
            K.Can(parent, at, new Vector3(size, size * 0.07f, size), Palette.Hex(0xF2B93A), euler, 0.12f);
            var top = Quaternion.Euler(euler) * new Vector3(0, size * 0.075f, 0);
            K.Can(parent, at + top, new Vector3(size * 0.68f, size * 0.012f, size * 0.68f), Palette.Hex(0xFFDD78), euler, 0.25f);
        }

        /// <summary>A heap of coins, spread wide at the foot.</summary>
        public void Coins(Transform parent, Vector3 at, float radius, int count, float size, int seed)
        {
            var random = new System.Random(seed);
            K.Solid(parent, GalioShapes.Lump, at + Vector3.up * radius * 0.16f, new Vector3(radius * 1.5f, radius * 0.5f, radius * 1.4f), Palette.Hex(0xD9982C), default, 0.1f);
            for (int i = 0; i < count; i++)
            {
                float a = (float)random.NextDouble() * Mathf.PI * 2f;
                float r = Mathf.Sqrt((float)random.NextDouble());
                float up = Mathf.Max(0f, (1f - r * r)) * radius * 0.42f;
                Coin(parent, at + new Vector3(Mathf.Cos(a) * r * radius, up + 0.02f, Mathf.Sin(a) * r * radius), size * (0.85f + (float)random.NextDouble() * 0.3f),
                    new Vector3(((float)random.NextDouble() - 0.5f) * 70f, a * 57f, ((float)random.NextDouble() - 0.5f) * 70f));
            }
        }

        /// <summary>A round shield, a crate, a barrel: the small change of a yard.</summary>
        public void Barrel(Transform parent, Vector3 at, float size, Color? tone = null)
        {
            var wood = tone ?? Wood;
            K.Solid(parent, GalioShapes.Barrel, at + Vector3.up * size * 0.5f, new Vector3(size * 0.72f, size, size * 0.72f), wood);
            K.Can(parent, at + Vector3.up * size * 0.26f, new Vector3(size * 0.76f, size * 0.03f, size * 0.76f), Iron);
            K.Can(parent, at + Vector3.up * size * 0.76f, new Vector3(size * 0.76f, size * 0.03f, size * 0.76f), Iron);
            K.Can(parent, at + Vector3.up * size, new Vector3(size * 0.6f, 0.012f, size * 0.6f), Color.Lerp(wood, Color.black, 0.3f));
        }

        public void Crate(Transform parent, Vector3 at, float size, float yaw)
        {
            var p = K.Pivot(parent, "Crate", at, new Vector3(0, yaw, 0));
            K.Box(p, Vector3.up * size * 0.5f, Vector3.one * size * 0.94f, Wood);
            for (int side = -1; side <= 1; side += 2)
            {
                K.Box(p, new Vector3(side * size * 0.44f, size * 0.5f, -size * 0.47f), new Vector3(size * 0.12f, size, size * 0.06f), WoodLight);
                K.Box(p, new Vector3(0, size * (0.5f + side * 0.44f), -size * 0.47f), new Vector3(size, size * 0.12f, size * 0.07f), WoodLight);
            }
        }

        /// <summary>The colour a class flies.</summary>
        public static Color ClassColor(HeroClassId id)
        {
            switch (id)
            {
                case HeroClassId.Knight: return Palette.Hex(0x3D7BF2);
                case HeroClassId.Duelist: return Palette.Hex(0xE2405A);
                case HeroClassId.Brute: return Palette.Hex(0xE08A2E);
                case HeroClassId.Alchemist: return Palette.Hex(0x38B87C);
                default: return Palette.Hex(0xA65BE0);
            }
        }

        /// <summary>What a class carries when nothing better is worn: the model keys the Armory's own pieces use.</summary>
        public static GearLook Plain(GearSlot slot, HeroClassId id)
        {
            if (slot == GearSlot.Helm)
            {
                string cap = id == HeroClassId.Knight || id == HeroClassId.Brute ? "helm" : id == HeroClassId.Alchemist ? "hood" : "cap";
                return new GearLook(GearSlot.Helm, cap, GearRarity.Common, false, 0);
            }

            string blade = id == HeroClassId.Brute ? "axe" : id == HeroClassId.Alchemist ? "hammer" : id == HeroClassId.Bard ? "dagger" : "sword";
            return new GearLook(GearSlot.Weapon, blade, GearRarity.Common, false, 0);
        }

        /// <summary>A real item as a prop: its longest side is one metre times <paramref name="size"/>.</summary>
        public Transform Gear(Transform parent, GearLook look, Vector3 at, float size, Vector3 euler)
        {
            var holder = K.Pivot(parent, "Gear", at, euler);
            Stage.Cast.Heroes.BuildGearProp(holder, look);
            holder.localScale = Vector3.one * size;
            return holder;
        }
    }

    /// <summary>Frees a mesh made for one scene with that scene.</summary>
    internal sealed class StageMesh : MonoBehaviour
    {
        internal Mesh Mesh;

        private void OnDestroy()
        {
            if (Mesh != null) Destroy(Mesh);
        }
    }
}
