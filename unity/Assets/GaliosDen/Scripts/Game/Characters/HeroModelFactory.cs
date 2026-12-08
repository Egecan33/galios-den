using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// Builds every heir from shapes. The class sets the silhouette (cape and
    /// plume, coat and hat, fur and axe, robe and still, hat and oud), the
    /// look sets the person (skin, hair, beard, eyes, the family's crest
    /// colour) and the genes show on the body. The hero faces +Z, away from
    /// the fight camera, so every class is designed to read from behind first.
    /// The shapes are baked into one mesh per moving part, which keeps a hero
    /// at about a dozen draw calls however much detail it carries.
    /// </summary>
    public sealed partial class HeroModelFactory
    {
        // Shared materials of the hero kit.
        private static readonly Color Steel = Palette.Steel;
        private static readonly Color SteelDark = Palette.SteelDark;
        private static readonly Color Gold = Palette.Gold;
        private static readonly Color GoldDark = Palette.GoldDark;
        private static readonly Color Leather = Palette.Leather;
        private static readonly Color LeatherDark = Palette.Hex(0x3A2A22);
        private static readonly Color Wood = Palette.Hex(0x8A5A36);
        private static readonly Color WoodDark = Palette.Hex(0x5E3B24);
        private static readonly Color Ivory = Palette.Hex(0xF1E9D2);
        private static readonly Color EyeWhite = Palette.Hex(0xF7F4EE);
        private static readonly Color Pupil = Palette.Hex(0x15101A);
        private static readonly Color Mouth = Palette.Hex(0x5A2630);

        /// <summary>The head's ball: centre height in head space and radius.</summary>
        private const float HeadCentre = 0.12f;
        private const float HeadRadius = 0.25f;

        private const float GiantScale = 1.3f;
        private const float TinyScale = 0.72f;

        private readonly ModelKit _kit;

        public HeroModelFactory(ModelKit kit)
        {
            _kit = kit;
        }

        /// <summary>
        /// Builds an heir under <paramref name="parent"/>, facing +Z. The rig on
        /// the result animates exactly like the old knight's (Brace, Drink,
        /// Strike, Refuse all work), plus idle life of its own.
        /// </summary>
        public HeroModel Build(Transform parent, HeroClassId heroClass, IReadOnlyList<GeneId> genes, Look look, Look? parentLook = null) =>
            Build(parent, new HeroSpec(heroClass, genes, look, parentLook));

        public HeroModel Build(Transform parent, HeroSpec spec)
        {
            var go = new GameObject("Hero_" + spec.HeroClass);
            go.transform.SetParent(parent, false);
            var rig = go.AddComponent<CharacterRig>();
            rig.facing = 1f;
            var f = new Frame(spec, rig, new HeroKit());

            PlaceGenes(f);
            Skeleton(f);
            Head(f);
            switch (spec.HeroClass)
            {
                case HeroClassId.Duelist: Duelist(f); break;
                case HeroClassId.Brute: Brute(f); break;
                case HeroClassId.Alchemist: Alchemist(f); break;
                case HeroClassId.Bard: Bard(f); break;
                default: Knight(f); break;
            }

            Beard(f);
            Genes(f);

            bool mirrored = spec.Has(GeneId.MirrorHanded);
            if (mirrored) Mirror(f);

            // The Echo Blade's afterimage copies the weapon alone, so the weapon gets its own mesh.
            if (spec.Has(GeneId.EchoBlade) && f.SparkPivot != null) f.Groups.Add(f.SparkPivot.parent);
            int shapes = f.Kit.ShapeCount;
            f.Kit.Bake(rig.transform, f.Groups, _kit.Art.toonBaked, mirrored);

            var model = go.AddComponent<HeroModel>();
            // The ghost, the steam and the lantern glow are not baked: they fade and billboard.
            Extras(f, model);

            var actions = new HeroActions(f.Moves, mirrored, f.OudMount, f.EyesPivot)
            {
                Restless = spec.Has(GeneId.Restless),
                Shaky = spec.Has(GeneId.ShakyHands),
                Paranoid = spec.Has(GeneId.Paranoid),
                Sleepy = spec.Has(GeneId.Sleepy),
                Squeamish = spec.Has(GeneId.Squeamish),
            };
            rig.actions = actions;
            model.SetActions(actions);

            _kit.BlobShadow(rig.transform, 0.42f + f.TorsoW * 0.32f);
            rig.focus = f.Kit.Pivot(rig.transform, "Focus", new Vector3(0, f.Hip + 0.45f, 0));
            IdleLife(f);

            if (spec.Has(GeneId.Giant)) rig.transform.localScale = Vector3.one * GiantScale;
            else if (spec.Has(GeneId.Tiny)) rig.transform.localScale = Vector3.one * TinyScale;

            rig.Initialise();
            model.Initialise(rig, spec, mirrored, shapes);
            // One short step puts every pivot in its rest pose before the first frame is drawn.
            rig.Tick(1f / 120f);
            return model;
        }

        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionId = Shader.PropertyToID("_Emission");

        /// <summary>The Fallen Kin's wash: cold, pale and faintly lit from within.</summary>
        public static readonly Color ShadeTint = new Color(0.62f, 0.58f, 0.92f, 1f);

        /// <summary>
        /// Builds a fallen heir as an enemy (the Fallen Kin): the same class,
        /// genes and looks, turned to face the hero and washed in
        /// <see cref="ShadeTint"/>. The rig sits under a turned holder because
        /// the action layer owns the rig's own rotation; its clips still work.
        /// </summary>
        public HeroModel BuildShade(Transform parent, HeroSpec spec)
        {
            var holder = new GameObject("Shade_" + spec.HeroClass).transform;
            holder.SetParent(parent, false);
            holder.localRotation = Quaternion.Euler(0, 180, 0);
            var model = Build(holder, spec);
            var block = new MaterialPropertyBlock();
            foreach (var r in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.sharedMaterial != _kit.Art.toonBaked) continue;
                r.GetPropertyBlock(block);
                block.SetColor(ColorId, ShadeTint);
                block.SetFloat(EmissionId, 0.25f);
                r.SetPropertyBlock(block);
            }

            return model;
        }

        // ---------- Working state ----------

        /// <summary>What headgear covers the hair; decides what of the hair still shows.</summary>
        private enum Headgear
        {
            None,
            Helmet,
            Hat,
            Topknot,
        }

        /// <summary>Everything one build needs: proportions, colours, pivots and anchors other parts hang from.</summary>
        private sealed class Frame
        {
            public readonly HeroSpec Spec;
            public readonly CharacterRig Rig;
            public readonly HeroKit Kit;
            public readonly HashSet<Transform> Groups = new HashSet<Transform>();

            // Proportions in unit scale (Giant and Tiny scale the whole rig at the end).
            public float Hip = 0.7f;
            public float LegX = 0.15f;
            public float LegT = 0.2f;
            public float TorsoW = 0.6f;
            public float TorsoD = 0.42f;
            public float ShoulderX = 0.4f;
            public float ShoulderY = 0.56f;
            public float ArmT = 0.17f;
            public float ArmLen = 0.23f;
            public float NeckY = 0.82f;
            public float HeadScale = 1f;
            public float BeltY = 0.14f;
            public float Belly;

            // Colours.
            public readonly Color Skin;
            public readonly Color SkinShade;
            public readonly Color Blush;
            public readonly Color Hair;
            public readonly Color Brow;
            public readonly Color Eyes;
            public readonly Color Crest;
            public readonly Color CrestDark;
            public readonly Color Cloth;
            public readonly HairStyle Style;
            public readonly BeardStyle BeardStyle;

            // Pivots.
            public Transform Body;
            public Transform Head;
            public Transform EyesPivot;
            public Transform WeaponArm;
            public Transform OffArm;
            public Transform WeaponHand;
            public Transform OffHand;

            // Anchors the class sets for genes and hair.
            public Headgear Gear;
            public float HeadTop = 0.42f;
            public float BrimY = 0.36f;
            public Vector3 FeatherAt = new Vector3(-0.2f, 0.34f, -0.06f);
            public Vector3 FeatherEuler = new Vector3(-25, 0, 25);
            public float BeltRx = 0.31f;
            public float BeltRz = 0.23f;
            public float CollarY = 0.66f;
            public Color HandColor;
            public float HandSize = 0.16f;
            public bool BandagedHands;
            public float Expression;

            // Anchors the actions and effects use.
            public Transform SparkPivot;
            public Transform TipPivot;
            public Transform ShieldPivot;
            public Transform ThrowPivot;
            public Transform CastPivot;
            public Transform OudMount;
            public Vector3 StillTop;
            public HeroMoves Moves = HeroMoves.Sword;

            // Where each gene's look went, decided before anything is built.
            public readonly Dictionary<GeneId, Slot> Placed = new Dictionary<GeneId, Slot>();
            public int Badges;
            public bool Gloved;
            public Transform Lantern;
            public readonly List<Transform> Floaters = new List<Transform>();

            public Frame(HeroSpec spec, CharacterRig rig, HeroKit kit)
            {
                Spec = spec;
                Rig = rig;
                Kit = kit;
                var look = spec.Look;
                Skin = HeroLooks.SkinFor(look, spec.Genes);
                SkinShade = Color.Lerp(Skin, Palette.Hex(0x6B2E2A), 0.18f);
                Blush = Color.Lerp(Skin, Palette.Hex(0xFF5A6A), 0.32f);
                Hair = HeroLooks.HairFor(look, spec.Genes);
                Brow = Color.Lerp(Hair, Palette.Hex(0x1A1418), 0.25f);
                Eyes = HeroLooks.EyesFor(look, spec.Genes);
                Crest = HeroLooks.Crest(look);
                CrestDark = Color.Lerp(Crest, Palette.Night, 0.45f);
                Cloth = HeroLooks.ClassColor(spec.HeroClass);
                Style = HeroLooks.Style(look);
                BeardStyle = spec.Has(GeneId.OldSoul) ? BeardStyle.Long : HeroLooks.Beard(look);
                HandColor = Skin;
                BandagedHands = spec.Has(GeneId.Butterfingers);
                // A little personality from the dice that are already rolled: brows, mouth.
                Expression = ((look.eyeColor * 7 + look.hairStyle * 3 + look.skinTone) % 5) / 4f;
                if (spec.Has(GeneId.Tiny)) HeadScale = 1.3f;
            }

            public bool Has(GeneId gene) => Spec.Has(gene);
        }

        // ---------- Skeleton ----------

        /// <summary>Class proportions first, then genes bend them; then the pivots the rig drives.</summary>
        private static void Skeleton(Frame f)
        {
            switch (f.Spec.HeroClass)
            {
                case HeroClassId.Duelist:
                    f.Hip = 0.78f; f.LegT = 0.16f; f.LegX = 0.12f; f.TorsoW = 0.5f; f.TorsoD = 0.36f;
                    f.ShoulderX = 0.33f; f.ShoulderY = 0.54f; f.ArmT = 0.14f; f.ArmLen = 0.24f; f.NeckY = 0.8f;
                    break;
                case HeroClassId.Brute:
                    f.Hip = 0.64f; f.LegT = 0.25f; f.LegX = 0.21f; f.TorsoW = 0.86f; f.TorsoD = 0.56f;
                    f.ShoulderX = 0.56f; f.ShoulderY = 0.6f; f.ArmT = 0.25f; f.ArmLen = 0.25f; f.NeckY = 0.86f;
                    break;
                case HeroClassId.Alchemist:
                    f.Hip = 0.68f; f.TorsoW = 0.56f; f.TorsoD = 0.42f; f.ShoulderX = 0.37f; f.ArmT = 0.17f;
                    break;
                case HeroClassId.Bard:
                    f.Hip = 0.7f; f.TorsoW = 0.58f; f.ShoulderX = 0.39f;
                    break;
                default:
                    f.TorsoW = 0.64f; f.TorsoD = 0.46f; f.ShoulderX = 0.43f; f.ArmT = 0.19f;
                    break;
            }

            if (f.Has(GeneId.Giant))
            {
                f.TorsoW *= 1.14f; f.TorsoD *= 1.12f; f.ShoulderX *= 1.12f; f.ArmT *= 1.18f; f.LegT *= 1.15f; f.LegX *= 1.15f;
            }

            if (f.Has(GeneId.Tiny))
            {
                f.Hip *= 0.86f; f.LegT *= 0.95f;
            }

            if (f.Has(GeneId.IronGut))
            {
                f.Belly = 0.16f; f.TorsoW *= 1.08f; f.ShoulderX += 0.03f;
            }

            f.BeltRx = f.TorsoW * 0.5f + f.Belly * 0.4f;
            f.BeltRz = f.TorsoD * 0.5f + f.Belly;

            var k = f.Kit;
            var root = f.Rig.transform;
            f.Body = k.Pivot(root, "Body", new Vector3(0, f.Hip, 0));
            f.Rig.body = f.Body;
            f.Groups.Add(f.Body);

            f.Head = k.Pivot(f.Body, "Head", new Vector3(0, f.NeckY, 0));
            f.Head.localScale = Vector3.one * f.HeadScale;
            f.Rig.head = f.Head;
            f.Groups.Add(f.Head);

            f.WeaponArm = k.Pivot(f.Body, "WeaponArm", new Vector3(f.ShoulderX, f.ShoulderY, 0));
            f.OffArm = k.Pivot(f.Body, "OffArm", new Vector3(-f.ShoulderX, f.ShoulderY, 0));
            f.Rig.weaponArm = f.WeaponArm;
            f.Rig.offArm = f.OffArm;
            f.Groups.Add(f.WeaponArm);
            f.Groups.Add(f.OffArm);
            float hand = -2f * f.ArmLen - 0.03f;
            f.WeaponHand = k.Pivot(f.WeaponArm, "Hand", new Vector3(0, hand, 0));
            f.OffHand = k.Pivot(f.OffArm, "Hand", new Vector3(0, hand, 0));

            // Neck: always skin, the collar and armour sit on it.
            k.Can(f.Body, new Vector3(0, f.NeckY - 0.08f, 0), new Vector3(0.17f, 0.07f, 0.17f), f.SkinShade);
        }

        // ---------- Head and face ----------

        private static void Head(Frame f)
        {
            var k = f.Kit;
            var h = f.Head;
            k.Ball(h, new Vector3(0, HeadCentre, 0), Vector3.one * HeadRadius * 2f, f.Skin);
            // Jaw: a softer, slightly wider lower face reads as a face rather than a ball.
            k.Ball(h, new Vector3(0, 0.03f, 0.03f), new Vector3(0.44f, 0.3f, 0.42f), f.Skin);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Ball(h, new Vector3(0.245f * s, 0.1f, -0.01f), new Vector3(0.07f, 0.11f, 0.08f), f.Skin);
                k.Ball(h, new Vector3(0.135f * s, 0.035f, 0.205f), new Vector3(0.075f, 0.045f, 0.03f), f.Blush);
            }

            var nose = f.Has(GeneId.ThinSkinned) ? Color.Lerp(f.Skin, Palette.Hex(0xE8324A), 0.6f) : f.SkinShade;
            float noseSize = f.Has(GeneId.ThinSkinned) ? 1.35f : 1f;
            k.Ball(h, new Vector3(0, 0.07f, 0.248f), new Vector3(0.075f, 0.07f, 0.075f) * noseSize, nose);

            // Both eyes on one pivot at eye height: the rig blinks them by squashing it.
            f.EyesPivot = k.Pivot(h, "Eyes", new Vector3(0, 0.135f, 0));
            f.Rig.eyes.Add(f.EyesPivot);
            f.Groups.Add(f.EyesPivot);
            bool squint = f.Has(GeneId.NightBlind);
            float glow = HeroLooks.EyeGlowFor(f.Spec.Genes);
            // Paranoid: small pupils in wide eyes.
            float pupil = f.Has(GeneId.Paranoid) ? 0.62f : 1f;
            for (int s = -1; s <= 1; s += 2)
            {
                float x = 0.097f * s;
                k.Ball(f.EyesPivot, new Vector3(x, 0, 0.2f), new Vector3(0.12f, 0.13f, 0.1f), EyeWhite);
                k.Ball(f.EyesPivot, new Vector3(x, -0.004f, 0.242f), new Vector3(0.078f, 0.088f, 0.04f), f.Eyes, emission: glow);
                k.Ball(f.EyesPivot, new Vector3(x, -0.004f, 0.256f), new Vector3(0.042f * pupil, 0.05f * pupil, 0.02f), Pupil);
                k.Ball(f.EyesPivot, new Vector3(x + 0.016f, 0.02f, 0.266f), new Vector3(0.024f, 0.024f, 0.01f), Color.white, emission: 2.5f);
            }

            // Brows: hair-coloured, angled by personality; a squint pulls them down hard.
            float tilt = squint ? 16f : Mathf.Lerp(-8f, 14f, f.Expression);
            float browY = squint ? 0.205f : 0.228f;
            if (f.Has(GeneId.Paranoid) && !squint)
            {
                // Raised, worried brows.
                tilt = -14f;
                browY = 0.245f;
            }
            for (int s = -1; s <= 1; s += 2)
            {
                k.Box(h, new Vector3(0.1f * s, browY, 0.214f), new Vector3(0.105f, 0.028f, 0.04f), f.Brow,
                    new Vector3(0, -14f * s, tilt * s));
            }

            if (squint || f.Has(GeneId.Sleepy))
            {
                // Heavy lids over the top half of each eye: a squint, or eyes that want to close.
                for (int s = -1; s <= 1; s += 2)
                {
                    k.Ball(f.Head, new Vector3(0.097f * s, 0.168f, 0.213f), new Vector3(0.13f, 0.075f, 0.1f), f.SkinShade, new Vector3(0, 0, -8f * s));
                }
            }

            Hair(f);
        }

        /// <summary>
        /// The hair the headgear leaves visible. Without headgear the whole
        /// style shows; under a helmet a fringe under the brim and whatever
        /// hangs below it at the back; hats sit on top of the full style.
        /// </summary>
        private static void Hair(Frame f)
        {
            var k = f.Kit;
            var h = f.Head;
            var hair = f.Hair;
            var style = f.Style;
            bool helmet = f.Spec.HeroClass == HeroClassId.Knight;
            bool hat = f.Spec.HeroClass == HeroClassId.Duelist || f.Spec.HeroClass == HeroClassId.Bard;

            if (!helmet)
            {
                if (style == HairStyle.Shaved)
                {
                    k.Ball(h, new Vector3(0, 0.17f, -0.03f), new Vector3(0.52f, 0.44f, 0.52f), Color.Lerp(hair, f.Skin, 0.45f));
                }
                else if (style == HairStyle.Curly)
                {
                    k.Ball(h, new Vector3(0, 0.2f, -0.05f), new Vector3(0.54f, 0.44f, 0.52f), hair);
                    for (int i = 0; i < 11; i++)
                    {
                        float a = (i / 11f) * Mathf.PI * 2f;
                        var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                        // Skip the face: curls only round the sides, the back and the crown.
                        if (dir.z > 0.55f) continue;
                        k.Ball(h, new Vector3(0, 0.22f, -0.06f) + dir * 0.23f + Vector3.up * (0.06f * Mathf.Sin(a * 3f)),
                            Vector3.one * (0.17f + 0.03f * Mathf.Sin(a * 5f)), hair);
                    }

                    if (!hat)
                    {
                        for (int i = -1; i <= 1; i++) k.Ball(h, new Vector3(0.1f * i, 0.4f, -0.04f + 0.04f * Mathf.Abs(i)), Vector3.one * 0.18f, hair);
                    }

                    for (int i = -1; i <= 1; i++) k.Ball(h, new Vector3(0.09f * i, 0.32f, 0.17f), new Vector3(0.12f, 0.1f, 0.1f), hair);
                }
                else
                {
                    k.Ball(h, new Vector3(0, 0.2f, -0.05f), new Vector3(0.54f, 0.44f, 0.52f), hair);
                    if (style == HairStyle.Long)
                    {
                        k.Ball(h, new Vector3(0.07f, 0.315f, 0.165f), new Vector3(0.3f, 0.1f, 0.12f), hair, new Vector3(0, 0, -12));
                        k.Ball(h, new Vector3(-0.1f, 0.31f, 0.16f), new Vector3(0.14f, 0.09f, 0.1f), hair, new Vector3(0, 0, 18));
                    }
                    else
                    {
                        for (int i = -1; i <= 1; i++)
                        {
                            k.Ball(h, new Vector3(0.09f * i, 0.315f - 0.01f * Mathf.Abs(i), 0.17f), new Vector3(0.15f, 0.09f, 0.1f), hair,
                                new Vector3(0, 0, -14f * i));
                        }
                    }

                    if (style == HairStyle.Short)
                    {
                        for (int s = -1; s <= 1; s += 2) k.Box(h, new Vector3(0.232f * s, 0.12f, 0.07f), new Vector3(0.04f, 0.09f, 0.05f), hair);
                    }
                }
            }
            else
            {
                // Under the helmet: a fringe of locks under the brim, unless shaved.
                if (style != HairStyle.Shaved)
                {
                    for (int i = -1; i <= 1; i++)
                    {
                        k.Ball(h, new Vector3(0.095f * i, 0.262f - 0.012f * Mathf.Abs(i), 0.205f), new Vector3(0.12f, 0.075f, 0.07f), hair,
                            new Vector3(0, 0, -16f * i));
                    }
                }

                if (style == HairStyle.Short || style == HairStyle.Curly)
                {
                    for (int s = -1; s <= 1; s += 2) k.Ball(h, new Vector3(0.215f * s, 0.06f, 0.1f), new Vector3(0.05f, 0.11f, 0.06f), hair);
                }

                if (style == HairStyle.Curly)
                {
                    for (int i = 0; i < 5; i++)
                    {
                        float x = (i - 2) * 0.085f;
                        k.Ball(h, new Vector3(x, -0.06f - 0.015f * Mathf.Abs(i - 2), -0.2f + 0.02f * Mathf.Abs(i - 2)), Vector3.one * 0.12f, hair);
                    }
                }
            }

            // Hanging styles sway; they hang lower when a helmet pushes them down.
            float hang = helmet ? -0.04f : 0f;
            switch (style)
            {
                case HairStyle.Long:
                {
                    var back = k.Pivot(h, "HairBack", new Vector3(0, 0.26f + hang, -0.16f));
                    k.Pill(back, new Vector3(0, -0.16f, -0.035f), new Vector3(0.44f, 0.18f, 0.18f), hair);
                    // Three locks at the ends, so it falls as hair rather than a block.
                    for (int i = -1; i <= 1; i++)
                    {
                        k.Pill(back, new Vector3(0.13f * i, -0.36f + 0.03f * Mathf.Abs(i), -0.04f), new Vector3(0.15f, 0.15f, 0.14f), hair, new Vector3(0, 0, -8f * i));
                    }
                    Sway(f, back, 2.5f, 0.35f, 0.25f);
                    if (!helmet)
                    {
                        for (int s = -1; s <= 1; s += 2)
                        {
                            k.Pill(h, new Vector3(0.215f * s, 0.0f, 0.075f), new Vector3(0.09f, 0.15f, 0.1f), hair, new Vector3(0, 0, -6f * s));
                        }
                    }

                    break;
                }

                case HairStyle.Ponytail:
                {
                    float y = helmet ? 0.08f : 0.27f;
                    var tail = k.Pivot(h, "Ponytail", new Vector3(0, y, -0.27f));
                    k.Can(tail, Vector3.zero, new Vector3(0.09f, 0.03f, 0.09f), f.Crest, new Vector3(70, 0, 0));
                    k.Pill(tail, new Vector3(0, -0.14f, -0.07f), new Vector3(0.14f, 0.16f, 0.13f), hair, new Vector3(28, 0, 0));
                    k.Ball(tail, new Vector3(0, -0.3f, -0.08f), new Vector3(0.11f, 0.14f, 0.1f), hair);
                    Sway(f, tail, 4f, 0.5f, 0.45f);
                    break;
                }

                case HairStyle.Braids:
                {
                    var braids = k.Pivot(h, "Braids", new Vector3(0, 0.1f + hang, -0.18f));
                    for (int s = -1; s <= 1; s += 2)
                    {
                        for (int i = 0; i < 4; i++)
                        {
                            float size = 0.095f - i * 0.007f;
                            k.Ball(braids, new Vector3(0.14f * s, -0.07f - i * 0.075f, -0.03f - i * 0.012f), new Vector3(size, size * 0.95f, size), hair);
                        }

                        k.Can(braids, new Vector3(0.14f * s, -0.37f, -0.08f), new Vector3(0.05f, 0.02f, 0.05f), f.Crest);
                        k.Ball(braids, new Vector3(0.14f * s, -0.42f, -0.08f), new Vector3(0.06f, 0.08f, 0.06f), hair);
                    }

                    Sway(f, braids, 3f, 0.45f, 0.35f);
                    break;
                }
            }
        }

        /// <summary>Beards and the mouth on top of them. Old Soul always wears the long one.</summary>
        private static void Beard(Frame f)
        {
            var k = f.Kit;
            var h = f.Head;
            var beardColor = f.Hair;
            float mouthZ = 0.212f;
            switch (f.BeardStyle)
            {
                case BeardStyle.Stubble:
                    k.Ball(h, new Vector3(0, -0.005f, 0.045f), new Vector3(0.45f, 0.24f, 0.4f), Color.Lerp(f.Skin, beardColor, 0.42f));
                    mouthZ = 0.228f;
                    break;
                case BeardStyle.Full:
                case BeardStyle.Long:
                    k.Ball(h, new Vector3(0, -0.035f, 0.06f), new Vector3(0.46f, 0.3f, 0.42f), beardColor);
                    k.Ball(h, new Vector3(0, -0.1f, 0.12f), new Vector3(0.3f, 0.2f, 0.24f), beardColor);
                    if (f.BeardStyle == BeardStyle.Long)
                    {
                        k.Cone(h, new Vector3(0, -0.3f, 0.15f), new Vector3(0.3f, 0.36f, 0.22f), beardColor, new Vector3(188, 0, 0));
                        k.Ball(h, new Vector3(0, -0.2f, 0.15f), new Vector3(0.28f, 0.22f, 0.2f), beardColor);
                    }

                    // Moustache.
                    for (int s = -1; s <= 1; s += 2)
                    {
                        k.Pill(h, new Vector3(0.055f * s, 0.018f, 0.248f), new Vector3(0.05f, 0.06f, 0.045f), beardColor, new Vector3(0, 0, 68f * s));
                    }

                    mouthZ = 0.262f;
                    break;
            }

            // Mouth: a smile, a flat line or a grim set, from the same personality dial as the brows.
            float y = f.BeardStyle >= BeardStyle.Full ? -0.025f : -0.02f;
            if (f.Has(GeneId.Optimist))
            {
                // A wide open grin with teeth: the one face that reads from across the room.
                k.Ball(h, new Vector3(0, y - 0.016f, mouthZ - 0.012f), new Vector3(0.17f, 0.085f, 0.05f), Mouth);
                k.Box(h, new Vector3(0, y + 0.008f, mouthZ + 0.006f), new Vector3(0.13f, 0.024f, 0.02f), EyeWhite);
                for (int s = -1; s <= 1; s += 2)
                {
                    k.Ball(h, new Vector3(0.14f * s, 0.045f, 0.2f), new Vector3(0.08f, 0.05f, 0.035f), Color.Lerp(f.Skin, Palette.Hex(0xFF5A6A), 0.5f));
                }
            }
            else if (f.Expression < 0.4f)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    k.Box(h, new Vector3(0.025f * s, y + 0.004f, mouthZ), new Vector3(0.05f, 0.016f, 0.02f), Mouth, new Vector3(0, 0, 16f * s));
                }
            }
            else
            {
                k.Box(h, new Vector3(0, y, mouthZ), new Vector3(f.Expression > 0.8f ? 0.08f : 0.065f, 0.016f, 0.02f), Mouth);
            }
        }

        // ---------- Limbs ----------

        /// <summary>A leg from the hip to the floor; the boot is the class's.</summary>
        private static Transform Leg(Frame f, int side, Color pants)
        {
            var k = f.Kit;
            var leg = k.Pivot(f.Rig.transform, side < 0 ? "LeftLeg" : "RightLeg", new Vector3(f.LegX * side, f.Hip, 0));
            float half = f.Hip * 0.5f;
            k.Pill(leg, new Vector3(0, -half, 0), new Vector3(f.LegT, half, f.LegT), pants);
            if (side < 0) f.Rig.leftLeg = leg;
            else f.Rig.rightLeg = leg;
            f.Groups.Add(leg);
            return leg;
        }

        /// <summary>A rounded boot with a sole; <paramref name="shaft"/> is how far up the shin it reaches.</summary>
        private static void Boot(Frame f, Transform leg, Color boot, float shaft, Color? cuff = null)
        {
            var k = f.Kit;
            float floor = -f.Hip;
            float w = f.LegT;
            k.Ball(leg, new Vector3(0, floor + 0.075f, 0.05f), new Vector3(w * 1.3f, 0.16f, w * 1.85f), boot);
            k.Box(leg, new Vector3(0, floor + 0.02f, 0.04f), new Vector3(w * 1.25f, 0.04f, w * 1.8f), LeatherDark);
            if (shaft > 0f) k.Can(leg, new Vector3(0, floor + 0.08f + shaft * 0.5f, 0), new Vector3(w * 1.22f, shaft * 0.5f, w * 1.22f), boot);
            if (cuff.HasValue) k.Can(leg, new Vector3(0, floor + 0.1f + shaft, 0), new Vector3(w * 1.42f, 0.04f, w * 1.42f), cuff.Value);
        }

        /// <summary>The upper arm and elbow in one colour; sleeves and pads are the outfit's.</summary>
        private static void UpperArm(Frame f, Transform arm, Color color, float thickness)
        {
            f.Kit.Pill(arm, new Vector3(0, -f.ArmLen, 0), new Vector3(thickness, f.ArmLen, thickness), color);
        }

        /// <summary>A hand: a mitten with a thumb, gloved or bare, or bandaged for Butterfingers.</summary>
        private static void Hand(Frame f, Transform hand, Color glove)
        {
            var k = f.Kit;
            float s = f.HandSize;
            if (f.BandagedHands)
            {
                var wrap = Palette.Hex(0xEFE8D8);
                var seam = Palette.Hex(0xCFC3AA);
                k.Ball(hand, Vector3.zero, new Vector3(s, s * 1.05f, s), wrap);
                k.Ball(hand, new Vector3(0.05f, 0.01f, 0.04f), Vector3.one * s * 0.45f, wrap);
                k.Ring(hand, new Vector3(0, 0.035f, 0), new Vector3(s * 1.05f, s * 0.6f, s * 1.05f), seam, new Vector3(12, 0, 0));
                k.Ring(hand, new Vector3(0, -0.025f, 0), new Vector3(s * 1.02f, s * 0.6f, s * 1.02f), seam, new Vector3(-10, 0, 0));
                k.Box(hand, new Vector3(-0.03f, -0.08f, -0.04f), new Vector3(0.03f, 0.1f, 0.012f), wrap, new Vector3(0, 0, 18));
                return;
            }

            if (f.Gloved) glove = Palette.Hex(0x7A5034);
            k.Ball(hand, Vector3.zero, new Vector3(s, s * 1.05f, s), glove);
            k.Ball(hand, new Vector3(0.05f, 0.015f, 0.04f), Vector3.one * s * 0.45f, glove);
        }

        /// <summary>Registers a hanging part: it gets its own spring and its own baked mesh.</summary>
        private static void Sway(Frame f, Transform bone, float amplitude, float frequency, float inertia)
        {
            f.Rig.AddSway(bone, amplitude, frequency, inertia);
            f.Groups.Add(bone);
        }

        // ---------- Finishing ----------

        /// <summary>Mirror-Handed: the whole body is reflected, so the weapon, the shield and every asymmetric piece swap sides and the strike uses the left arm.</summary>
        private static void Mirror(Frame f)
        {
            HeroKit.MirrorPivots(f.Rig.transform);
            var rig = f.Rig;
            rig.weaponRest = HeroKit.MirrorEuler(rig.weaponRest);
            rig.weaponRaised = HeroKit.MirrorEuler(rig.weaponRaised);
            rig.weaponStruck = HeroKit.MirrorEuler(rig.weaponStruck);
            rig.offArmGuard = HeroKit.MirrorEuler(rig.offArmGuard);
        }

        private static void IdleLife(Frame f)
        {
            var rig = f.Rig;
            rig.breathRate = f.Has(GeneId.OldSoul) ? 0.22f : 0.3f;
            rig.breathDepth = f.Spec.HeroClass == HeroClassId.Brute ? 0.045f : 0.032f;
            rig.lookAround = f.Has(GeneId.NightBlind) ? 7f : 11f;
            rig.weightShift = 0.014f;
            rig.bobAmplitude = 0.018f;
            rig.bobSpeed = f.Spec.HeroClass == HeroClassId.Brute ? 0.9f : 1.1f;
            if (f.Has(GeneId.OldSoul)) rig.hunch += 11f;
            if (f.Has(GeneId.Giant)) rig.bobSpeed *= 0.85f;
            if (f.Has(GeneId.Tiny)) rig.bobSpeed *= 1.25f;
            // Light feet bounce, heavy feet plant; a restless body never settles.
            if (f.Has(GeneId.Lightfoot)) { rig.bobSpeed *= 1.3f; rig.bobAmplitude *= 1.6f; }
            if (f.Has(GeneId.HeavyStep)) { rig.bobSpeed *= 0.8f; rig.bobAmplitude *= 0.6f; }
            if (f.Has(GeneId.Restless)) rig.weightShift *= 2.2f;
            if (f.Has(GeneId.Daydreamer)) rig.lookAround *= 1.6f;
        }
    }
}
