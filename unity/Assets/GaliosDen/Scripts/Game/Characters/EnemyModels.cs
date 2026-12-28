using System;
using System.Collections.Generic;
using GaliosDen.Game.Art;
using UnityEngine;
using UnityEngine.Rendering;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// The new enemies and the First Keeper, looked up by catalogue id. Every
    /// model is built the way the heroes are: shapes recorded against pivots,
    /// then baked into one vertex-coloured mesh per moving part, so a whole
    /// enemy draws in about ten calls however much detail it carries. Each
    /// reads from its outline first and wears its biome's colours; idle life
    /// beyond the rig's bob and breath lives on an <see cref="EnemyLife"/>.
    /// Enemies face -Z, toward the hero and the fight camera.
    /// <see cref="CastBuilder.Enemy"/> asks <see cref="Has"/> first, so a
    /// catalogue entry with one of these ids gets its model automatically.
    /// </summary>
    public sealed partial class EnemyModels
    {
        public const string FirstKeeperId = "first-keeper";
        public const string MirrorShadeId = "mirror-shade";

        private static readonly string[] AllIds =
        {
            // The Crypt
            "gravedigger", "coffin-mimic", "candle-wraith", "bone-hound",
            // The Hex Library
            "ink-imp", "librarian-lich", "living-tome", "crystal-golem",
            // The Ossuary Forge
            "forge-golem", "ember-bats", "chain-jailer", "slag-slime",
            // The Shadow Court
            "masked-courtier", "royal-executioner", "twin-shadows", "crossbow-guard",
            // The Deep
            "abyss-eye", "rust-sentinel", "den-leech", MirrorShadeId,
            // The final boss
            FirstKeeperId,
        };

        private static readonly HashSet<string> IdSet = new HashSet<string>(AllIds, StringComparer.Ordinal);
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionId = Shader.PropertyToID("_Emission");
        private static readonly int RimId = Shader.PropertyToID("_RimStrength");

        private readonly ModelKit _kit;
        private readonly CastBuilder _cast;
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();

        public EnemyModels(ModelKit kit, CastBuilder cast)
        {
            _kit = kit;
            _cast = cast;
        }

        /// <summary>Every id this factory builds, the First Keeper last.</summary>
        public static IReadOnlyList<string> Ids => AllIds;

        /// <summary>True when <paramref name="id"/> has a model here.</summary>
        public static bool Has(string id) => !string.IsNullOrEmpty(id) && IdSet.Contains(id);

        /// <summary>Builds the enemy <paramref name="id"/> under <paramref name="parent"/>, facing -Z.</summary>
        public CharacterRig Build(Transform parent, string id)
        {
            switch (id)
            {
                case "gravedigger": return Gravedigger(parent);
                case "coffin-mimic": return CoffinMimic(parent);
                case "candle-wraith": return CandleWraith(parent);
                case "bone-hound": return BoneHound(parent);
                case "ink-imp": return InkImp(parent);
                case "librarian-lich": return LibrarianLich(parent);
                case "living-tome": return LivingTome(parent);
                case "crystal-golem": return CrystalGolem(parent);
                case "forge-golem": return ForgeGolem(parent);
                case "ember-bats": return EmberBats(parent);
                case "chain-jailer": return ChainJailer(parent);
                case "slag-slime": return SlagSlime(parent);
                case "masked-courtier": return MaskedCourtier(parent);
                case "royal-executioner": return RoyalExecutioner(parent);
                case "twin-shadows": return TwinShadows(parent);
                case "crossbow-guard": return CrossbowGuard(parent);
                case "abyss-eye": return AbyssEye(parent);
                case "rust-sentinel": return RustSentinel(parent);
                case "den-leech": return DenLeech(parent);
                case MirrorShadeId: return MirrorShade(parent, _cast.MirrorSubject);
                case FirstKeeperId: return FirstKeeper(parent);
                default: throw new ArgumentException("No enemy model for id '" + id + "'.", nameof(id));
            }
        }

        // ---------- Build frame ----------

        /// <summary>One build: the rig, the shape kit, the idle motions and the pivots that bake apart.</summary>
        private sealed class Frame
        {
            public CharacterRig Rig;
            public EnemyKit Kit;
            public EnemyLife Life;
            public readonly HashSet<Transform> Groups = new HashSet<Transform>();

            public Transform Root => Rig.transform;
        }

        private static Frame Begin(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rig = go.AddComponent<CharacterRig>();
            rig.facing = -1f;
            var life = go.AddComponent<EnemyLife>();
            return new Frame { Rig = rig, Kit = new EnemyKit(), Life = life };
        }

        /// <summary>A pivot that only places shapes: they bake with the moving part above it.</summary>
        private static Transform Pivot(Frame f, Transform parent, string name, Vector3 position, Vector3 euler = default) =>
            f.Kit.Pivot(parent, name, position, euler);

        /// <summary>A pivot that moves on its own: its shapes bake into a mesh of their own.</summary>
        private static Transform Part(Frame f, Transform parent, string name, Vector3 position, Vector3 euler = default)
        {
            var t = f.Kit.Pivot(parent, name, position, euler);
            f.Groups.Add(t);
            return t;
        }

        /// <summary>A hanging part with a spring of its own: chains, lanterns, tails, coat tails.</summary>
        private static Transform Hang(Frame f, Transform parent, string name, Vector3 position, float amplitude, float frequency, float inertia, Vector3 euler = default)
        {
            var t = Part(f, parent, name, position, euler);
            f.Rig.AddSway(t, amplitude, frequency, inertia);
            return t;
        }

        /// <summary>Bakes the shapes, adds the shadow and the focus, and wakes the rig and its idle life.</summary>
        private CharacterRig Finish(Frame f, float shadow, Vector3 focus, float scale = 1f)
        {
            f.Kit.Bake(f.Root, f.Groups, _kit.Art.toonBaked, FigureCache.Building);
            if (shadow > 0f) _kit.BlobShadow(f.Root, shadow);
            f.Rig.focus = f.Kit.Pivot(f.Root, "Focus", focus);
            if (!Mathf.Approximately(scale, 1f)) f.Root.localScale = Vector3.one * scale;
            f.Rig.Initialise();
            f.Life.Seal();
            f.Rig.Tick(1f / 120f);
            return f.Rig;
        }

        /// <summary>A named empty for combat views: weapon tip, cast origin, weak spot.</summary>
        private static Transform Anchor(Frame f, Transform parent, string name, Vector3 position) => f.Kit.Pivot(parent, name, position);

        // ---------- Shared parts ----------

        private static Transform Arm(Frame f, Transform body, string name, Vector3 shoulder, Color color, float thickness, float length = 0.25f, Vector3 euler = default)
        {
            var arm = Part(f, body, name, shoulder, euler);
            f.Kit.Pill(arm, new Vector3(0, -length, 0), new Vector3(thickness, length, thickness), color);
            return arm;
        }

        /// <summary>
        /// A fist closed round something that points along Z, <paramref name="s"/> across: four fingers rolled under and a thumb
        /// over them. <paramref name="side"/> is +1 on the arm at +X; <paramref name="euler"/> turns it to what it holds.
        /// </summary>
        private static void Fist(EnemyKit k, Transform arm, Vector3 at, float s, Color color, int side, Vector3 euler = default)
        {
            var fist = k.Pivot(arm, "Fist", at, euler);
            var knuckle = Color.Lerp(color, Palette.Hex(0x2A1230), 0.16f);
            k.Ball(fist, new Vector3(0.05f * side * s, 0.1f * s, 0), new Vector3(0.94f, 1f, 1.08f) * s, color);
            for (int i = 0; i < 4; i++)
            {
                float z = (i - 1.5f) * 0.255f * s;
                float full = (i == 0 || i == 3 ? 0.27f : 0.3f) * s;
                k.Stroke(fist, new[]
                {
                    new Vector4(0.42f * side * s, 0.06f * s, z, full), new Vector4(0.42f * side * s, -0.3f * s, z, full),
                    new Vector4(0.06f * side * s, -0.5f * s, z, full), new Vector4(-0.34f * side * s, -0.26f * s, z, full * 0.92f),
                }, 1f, Vector3.forward, i % 2 == 0 ? color : knuckle, steps: 2);
            }

            k.Stroke(fist, new[]
            {
                new Vector4(-0.1f * side * s, 0.36f * s, -0.42f * s, 0.34f * s), new Vector4(-0.42f * side * s, 0.12f * s, -0.46f * s, 0.32f * s), new Vector4(-0.46f * side * s, -0.16f * s, -0.2f * s, 0.24f * s),
            }, 1f, Vector3.up, color, steps: 2);
        }

        /// <summary>An open hand hanging from an arm: long bent fingers that run out in nails, <paramref name="s"/> across the palm.</summary>
        private static void Claw(EnemyKit k, Transform arm, Vector3 at, float s, Color color, Color nail, int side)
        {
            k.Ball(arm, at, new Vector3(0.8f, 0.95f, 0.95f) * s, color);
            for (int i = 0; i < 4; i++)
            {
                float z = (i - 1.6f) * 0.27f * s;
                float len = (i == 0 || i == 3 ? 0.86f : 1f) * s;
                k.Stroke(arm, new[]
                {
                    new Vector4(at.x + 0.12f * side * s, at.y - 0.2f * s, at.z + z, 0.29f * s), new Vector4(at.x + 0.24f * side * s, at.y - 0.2f * s - len * 0.45f, at.z + z * 1.2f, 0.25f * s),
                    new Vector4(at.x + 0.06f * side * s, at.y - 0.2f * s - len * 0.85f, at.z + z * 1.25f, 0.17f * s), new Vector4(at.x - 0.14f * side * s, at.y - 0.2f * s - len * 1.12f, at.z + z * 1.2f, 0.02f * s),
                }, 1f, Vector3.forward, color, nail, steps: 2);
            }

            k.Stroke(arm, new[]
            {
                new Vector4(at.x - 0.05f * side * s, at.y, at.z - 0.4f * s, 0.3f * s), new Vector4(at.x - 0.2f * side * s, at.y - 0.4f * s, at.z - 0.62f * s, 0.23f * s), new Vector4(at.x - 0.25f * side * s, at.y - 0.8f * s, at.z - 0.5f * s, 0.02f * s),
            }, 1f, Vector3.right, color, nail, steps: 2);
        }

        /// <summary>A shoulder piece in three plates that lap down the arm: a round cop over two lames, each with a bright rolled edge.</summary>
        private static void Pauldron(EnemyKit k, Transform pivot, Vector3 at, Vector3 size, int side, Color plate, Color under, Color edge, float tilt = 22f)
        {
            var turn = Quaternion.Euler(0, 0, -tilt * side);
            for (int i = 2; i >= 0; i--)
            {
                var step = turn * new Vector3(0.05f * i * size.x * side, -0.27f * i * size.y, 0);
                var full = Vector3.Scale(size, new Vector3(1f - 0.1f * i, 1f - 0.14f * i, 1f - 0.07f * i));
                k.Custom(pivot, CopMesh, at + step, full, i == 1 ? under : plate, turn.eulerAngles);
                k.Custom(pivot, CopEdge, at + step, full, edge, turn.eulerAngles);
            }
        }

        /// <summary>A breastplate for a person of the den, one unit each way: broad at the chest, drawn in at the waist.</summary>
        private static Mesh CuirassMesh => SculptMeshes.Trunk("GD_EnemyCuirass", new[] { 0.36f, 0.37f, 0.43f, 0.5f, 0.52f, 0.46f, 0.33f, 0.18f }, new[] { 0.4f, 0.41f, 0.46f, 0.53f, 0.53f, 0.44f, 0.32f, 0.18f }, 2.5f, 22);

        /// <summary>One lame of a skirt of plates, one unit wide and high.</summary>
        private static Mesh LameMesh => SculptMeshes.Hoop("GD_EnemyLame", new[] { new Vector2(0.545f, -0.5f), new Vector2(0.515f, 0f), new Vector2(0.48f, 0.5f) }, 0.04f, 22);

        private static Mesh CopMesh => ShapeMeshes.Lathe("GD_PauldronCop", new[]
        {
            new Vector2(0.47f, -0.16f), new Vector2(0.5f, 0f), new Vector2(0.475f, 0.2f), new Vector2(0.39f, 0.4f), new Vector2(0.23f, 0.54f), new Vector2(0f, 0.6f),
        }, 18, false);

        private static Mesh CopEdge => ShapeMeshes.Lathe("GD_PauldronEdge", new[]
        {
            new Vector2(0.45f, -0.2f), new Vector2(0.5f, -0.21f), new Vector2(0.525f, -0.15f), new Vector2(0.505f, -0.08f), new Vector2(0.48f, -0.08f),
        }, 18, false);

        /// <summary>A pair of legs from the hips to the floor, driven by the rig's walk.</summary>
        private static void Legs(Frame f, float hipY, float x, float thickness, Color leg, Color boot, Color sole)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                var pivot = Part(f, f.Root, side < 0 ? "LeftLeg" : "RightLeg", new Vector3(x * side, hipY, 0));
                float half = hipY * 0.5f;
                // Full at the thigh, a knee, a calf, and a boot with a real toe on a sole that stands proud of it.
                f.Kit.Stroke(pivot, new[]
                {
                    new Vector4(0, 0.03f, 0, thickness * 1.12f), new Vector4(0, -half * 0.45f, -0.008f, thickness * 1.12f), new Vector4(0, -half, -0.012f, thickness * 0.94f),
                    new Vector4(0, -half * 1.35f, 0.006f, thickness * 0.98f), new Vector4(0, -hipY + 0.06f, 0f, thickness * 0.76f),
                }, 1f, Vector3.forward, leg, steps: 2, sides: 10);
                float back = -thickness * 0.3f;
                f.Kit.Custom(pivot, SculptMeshes.Sole, new Vector3(0, -hipY, back), new Vector3(thickness * 1.42f, 0.042f, thickness * 2f), sole, new Vector3(0, 180, 0));
                f.Kit.Custom(pivot, SculptMeshes.Shoe, new Vector3(0, -hipY + 0.03f, back), new Vector3(thickness * 1.36f, 0.19f, thickness * 1.92f), boot, new Vector3(0, 180, 0));
                f.Kit.Custom(pivot, BootTop, new Vector3(0, -hipY + 0.24f, 0), new Vector3(thickness * 1.3f, 0.14f, thickness * 1.3f), boot);
                if (side < 0) f.Rig.leftLeg = pivot;
                else f.Rig.rightLeg = pivot;
            }
        }

        /// <summary>The leg of a short boot with its top turned over, one unit wide and high.</summary>
        private static Mesh BootTop => ShapeMeshes.Lathe("GD_EnemyBootTop", new[]
        {
            new Vector2(0.38f, -0.5f), new Vector2(0.43f, -0.3f), new Vector2(0.45f, 0.1f), new Vector2(0.52f, 0.12f), new Vector2(0.535f, 0.3f), new Vector2(0.5f, 0.48f), new Vector2(0.4f, 0.5f),
        }, 14, false);

        /// <summary>Two glowing eyes on a pivot of their own, so the rig can blink them.</summary>
        private static Transform GlowEyes(Frame f, Transform head, Vector3 centre, float spacing, Vector3 size, Color color, float emission, Vector3 euler = default)
        {
            var eyes = Part(f, head, "Eyes", centre);
            for (int s = -1; s <= 1; s += 2)
            {
                f.Kit.Ball(eyes, new Vector3(spacing * s, 0, 0), size, color, new Vector3(euler.x, euler.y * s, euler.z * s), emission);
            }

            f.Rig.eyes.Add(eyes);
            return eyes;
        }

        /// <summary>Cartoon eyes: white, a coloured iris, a pupil and a glint, on a blinking pivot.</summary>
        private static Transform CartoonEyes(Frame f, Transform head, Vector3 centre, float spacing, float size, Color iris, float irisGlow = 0f)
        {
            var eyes = Part(f, head, "Eyes", centre);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = spacing * s;
                f.Kit.Ball(eyes, new Vector3(x, 0, 0), new Vector3(size, size * 1.08f, size * 0.8f), EyeWhite);
                // An iris with a dark rim, deep at the top and lit from below, as the heirs have.
                var face = new Vector3(0, 180, 0);
                f.Kit.Custom(eyes, HeroFaceMeshes.Dab, new Vector3(x, -size * 0.04f, -size * 0.33f), new Vector3(size * 0.7f, size * 0.76f, size * 0.2f), Color.Lerp(iris, Pupil, 0.6f), face);
                f.Kit.Custom(eyes, HeroFaceMeshes.Iris, new Vector3(x, -size * 0.04f, -size * 0.37f), new Vector3(size * 0.58f, size * 0.64f, size * 0.18f), iris, face, irisGlow);
                f.Kit.Custom(eyes, HeroFaceMeshes.Dab, new Vector3(x, -size * 0.04f, -size * 0.42f), new Vector3(size * 0.3f, size * 0.36f, size * 0.12f), Pupil, face);
                f.Kit.Custom(eyes, HeroFaceMeshes.Dot, new Vector3(x + size * 0.13f, size * 0.14f, -size * 0.46f), new Vector3(0.18f, 0.18f, 0.08f) * size, Color.white, face, 2.5f);
            }

            f.Rig.eyes.Add(eyes);
            return eyes;
        }

        /// <summary>A flame on its own pivot that grows from its base, with a halo beside it; it flickers. A hollow one has no bright core, to leave room for a face.</summary>
        private Transform Flame(Frame f, Transform parent, string name, Vector3 position, float size, FlameColors colors, float haloSize, float flicker = 0.22f, bool hollow = false)
        {
            var flame = Part(f, parent, name, position);
            var k = f.Kit;
            k.Fade(flame, FlameMesh, Vector3.zero, new Vector3(size * 0.9f, size, size * 0.9f), colors.Inner, colors.Outer, default, 0.9f, 0.6f);
            if (!hollow)
            {
                k.Custom(flame, FlameMesh, new Vector3(0, 0.02f * size, -0.125f * size), new Vector3(size * 0.62f, size * 0.7f, size * 0.62f), colors.Inner, emission: 1.0f);
                k.Custom(flame, FlameMesh, new Vector3(0, 0.03f * size, -0.25f * size), new Vector3(size * 0.34f, size * 0.4f, size * 0.34f), colors.Core, emission: 1.4f);
            }

            Renderer halo = null;
            if (haloSize > 0f)
            {
                halo = Glow(parent, position + new Vector3(0, size * 0.35f, 0.05f), haloSize, colors.Halo, "Halo");
            }

            f.Life.Flicker(flame, flicker, halo, colors.Halo);
            return flame;
        }

        /// <summary>A soft disc that faces the camera and breathes; additive for light, alpha for shade.</summary>
        private Renderer Halo(Frame f, Transform parent, Vector3 position, float size, Color color, float breathe = 0.15f, float hz = 0.5f, bool additive = true)
        {
            var r = Glow(parent, position, size, color, "Halo", additive);
            f.Life.Halo(r.transform, r, color, breathe, hz, position.x * 0.37f + position.y * 0.21f);
            return r;
        }

        private Renderer Glow(Transform parent, Vector3 position, float size, Color color, string name, bool additive = true)
        {
            var go = new GameObject(name);
            var t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = position;
            t.localScale = Vector3.one * size;
            go.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Quad;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = additive ? _kit.Art.glowAdditive : _kit.Art.glowAlpha;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            _block.Clear();
            _block.SetColor(ColorId, color);
            r.SetPropertyBlock(_block);
            return r;
        }

        /// <summary>A chain of alternating links from <paramref name="from"/>, one link every <paramref name="step"/>.</summary>
        private static void Chain(EnemyKit k, Transform pivot, Vector3 from, Vector3 step, int links, float size, Color color)
        {
            var along = Quaternion.FromToRotation(Vector3.down, step.normalized);
            for (int i = 0; i < links; i++)
            {
                var turn = along * Quaternion.Euler(90, i % 2 == 0 ? 0 : 90, 0);
                k.Ring(pivot, from + step * i, new Vector3(size * 0.75f, size * 0.9f, size * 1.2f), color, turn.eulerAngles);
            }
        }

        /// <summary>Small cones in a row, pointing along <paramref name="point"/>: teeth, spikes, studs.</summary>
        private static void Teeth(EnemyKit k, Transform pivot, Vector3 from, Vector3 to, int count, Vector3 size, Color color, Vector3 point)
        {
            var turn = Quaternion.FromToRotation(Vector3.up, point.normalized).eulerAngles;
            for (int i = 0; i < count; i++)
            {
                float t = count == 1 ? 0.5f : i / (float)(count - 1);
                float jitter = 0.85f + 0.3f * Mathf.Abs(Mathf.Sin(i * 2.3f + from.x * 7f));
                k.Cone(pivot, Vector3.Lerp(from, to, t), size * jitter, color, turn);
            }
        }

        /// <summary>Places a shape on a sphere's surface at latitude / longitude, turned to stand on it.</summary>
        private static void OnSphere(EnemyKit k, Transform pivot, Mesh mesh, Vector3 centre, Vector3 radii, float latitude, float longitude,
            Vector3 scale, Color color, float spin = 0f, float emission = 0f, float lift = 0f)
        {
            float lat = latitude * Mathf.Deg2Rad;
            float lon = longitude * Mathf.Deg2Rad;
            var dir = new Vector3(Mathf.Cos(lat) * Mathf.Sin(lon), Mathf.Sin(lat), -Mathf.Cos(lat) * Mathf.Cos(lon));
            var point = centre + Vector3.Scale(dir, radii);
            var normal = new Vector3(dir.x / radii.x, dir.y / radii.y, dir.z / radii.z).normalized;
            var turn = Quaternion.FromToRotation(Vector3.up, normal) * Quaternion.Euler(0, spin, 0);
            k.Custom(pivot, mesh, point + normal * lift, scale, color, turn.eulerAngles, emission);
        }

        // ---------- Meshes ----------

        private static Mesh FlameMesh => ShapeMeshes.Lathe("GD_Flame", new[]
        {
            new Vector2(0f, 0f), new Vector2(0.3f, 0.1f), new Vector2(0.36f, 0.28f), new Vector2(0.27f, 0.52f),
            new Vector2(0.12f, 0.8f), new Vector2(0f, 1f),
        }, 12, false);

        private static Mesh DomeMesh => ShapeMeshes.Lathe("GD_Dome", new[]
        {
            new Vector2(0.5f, 0f), new Vector2(0.48f, 0.15f), new Vector2(0.4f, 0.32f), new Vector2(0.26f, 0.45f), new Vector2(0f, 0.5f),
        }, 18, false);

        private static Mesh Plate => ShapeMeshes.Lathe("GD_Plate", new[]
        {
            new Vector2(0f, -0.5f), new Vector2(0.5f, -0.3f), new Vector2(0.46f, 0.25f), new Vector2(0f, 0.5f),
        }, 5, true);

        // ---------- Colours ----------

        private static Color Hex(int rgb) => Palette.Hex(rgb);

        private static readonly Color EyeWhite = Palette.Hex(0xF7F4EE);
        private static readonly Color Pupil = Palette.Hex(0x15101A);
        private static readonly Color Soot = Palette.Hex(0x15101A);

        /// <summary>The four layers of a flame and the colour of the light it throws.</summary>
        private struct FlameColors
        {
            public Color Outer;
            public Color Inner;
            public Color Core;
            public Color Halo;

            public static FlameColors Candle => new FlameColors
            {
                Outer = Palette.Hex(0xFF5A0A), Inner = Palette.Hex(0xFFA21F), Core = Palette.Hex(0xFFF0C0), Halo = new Color(1f, 0.62f, 0.25f, 0.55f),
            };

            public static FlameColors GreenFire => new FlameColors
            {
                Outer = Palette.Hex(0x0E9A4A), Inner = Palette.Hex(0x3CEB78), Core = Palette.Hex(0xD8FFE2), Halo = new Color(0.3f, 1f, 0.55f, 0.5f),
            };

            public static FlameColors Forge => new FlameColors
            {
                Outer = Palette.Hex(0xE8360A), Inner = Palette.Hex(0xFF8A10), Core = Palette.Hex(0xFFE08A), Halo = new Color(1f, 0.45f, 0.12f, 0.6f),
            };

            public static FlameColors Keeper => new FlameColors
            {
                Outer = Palette.Hex(0xF09A2E), Inner = Palette.Hex(0xFFCD6D), Core = Palette.Hex(0xFFF6DA), Halo = new Color(1f, 0.8f, 0.43f, 0.6f),
            };
        }

        /// <summary>Recolours every baked toon mesh under <paramref name="root"/>: tint multiplies the vertex colours.</summary>
        private void Wash(Transform root, Color tint, float emission, float rim)
        {
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.sharedMaterial != _kit.Art.toonBaked) continue;
                r.GetPropertyBlock(_block);
                _block.SetColor(ColorId, tint);
                _block.SetFloat(EmissionId, emission);
                _block.SetFloat(RimId, rim);
                r.SetPropertyBlock(_block);
            }
        }
    }
}
