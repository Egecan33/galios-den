using System.Collections.Generic;
using GaliosDen.Core.Model;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// Builds the whole cast from shapes. Silhouette first: every archetype
    /// reads from its outline alone (robe cone, four legs, eight legs, one eye).
    /// The hero faces +Z, away from the camera; enemies face -Z, toward it.
    /// </summary>
    public sealed class CastBuilder
    {
        private readonly ModelKit _kit;
        private HeroModelFactory _heroes;
        private EnemyModels _models;

        public CastBuilder(ModelKit kit)
        {
            _kit = kit;
        }

        /// <summary>Builds heirs: class silhouette, inherited looks, genes on the body.</summary>
        public HeroModelFactory Heroes => _heroes ?? (_heroes = new HeroModelFactory(_kit));

        /// <summary>The newer enemies and the First Keeper, built by catalogue id (see <see cref="EnemyModels.Has"/>).</summary>
        public EnemyModels Models => _models ?? (_models = new EnemyModels(_kit, this));

        /// <summary>
        /// The heir the Mirror Shade reflects. The hero view keeps it current
        /// on every rebuild, so a Mirror Shade built later wears that heir.
        /// </summary>
        public HeroSpec MirrorSubject { get; set; } = HeroSpec.Default;

        /// <summary>
        /// A fallen heir's shade as an enemy (the Fallen Kin): the heir's own
        /// class, genes and looks, ghost-tinted and facing the hero.
        /// </summary>
        public CharacterRig FallenKin(Transform parent, HeroSpec fallenHeir) => Models.FallenKin(parent, fallenHeir);

        /// <summary>Marks an enemy as an elite: a gold outline and a soft gold glow. Call once, after the rig is built.</summary>
        public EliteOutline Elite(CharacterRig rig) => EliteOutline.Apply(rig, _kit.Art);

        public struct KnightColors
        {
            public Color Tunic;
            public Color Armor;
            public Color Cape;
            public Color Trim;
            public Color Skin;

            public static KnightColors Hero => new KnightColors
            {
                Tunic = Palette.HeroTunic, Armor = Palette.Steel, Cape = Palette.Cape, Trim = Palette.Gold, Skin = Palette.Skin,
            };

            public static KnightColors Shade => new KnightColors
            {
                Tunic = Palette.Hex(0x15111F), Armor = Palette.Hex(0x2B2540), Cape = Palette.Hex(0xB3122E), Trim = Palette.Hex(0xFF3B3B), Skin = Palette.Hex(0x0B0910),
            };

            public static KnightColors Mirror => new KnightColors
            {
                Tunic = Palette.Hex(0x2E2840), Armor = Palette.Hex(0x3A3550), Cape = Palette.Hex(0x7A3CF0), Trim = Palette.Gold, Skin = Palette.Hex(0xBFA6E8),
            };
        }

        public CharacterRig Knight(Transform parent, KnightColors c, float facing)
        {
            var rig = NewRig(parent, "Knight", facing);
            var k = _kit;
            float f = facing; // +1 for the hero, -1 for the mirror enemy

            var body = k.Pivot(rig.transform, "Body", new Vector3(0, 0.72f, 0));
            rig.body = body;
            k.Box(body, new Vector3(0, 0.36f, 0), new Vector3(0.62f, 0.6f, 0.42f), c.Tunic);
            k.Box(body, new Vector3(0, 0.44f, 0), new Vector3(0.68f, 0.46f, 0.48f), c.Armor);
            k.Box(body, new Vector3(0, 0.07f, 0), new Vector3(0.66f, 0.26f, 0.46f), c.Tunic);
            k.Box(body, new Vector3(0, 0.17f, 0), new Vector3(0.72f, 0.08f, 0.5f), Palette.Leather);
            k.Box(body, new Vector3(0, 0.17f, 0.26f * f), new Vector3(0.14f, 0.1f, 0.04f), c.Trim, emission: 0.2f);
            k.Ball(body, new Vector3(0.38f, 0.62f, 0), new Vector3(0.3f, 0.22f, 0.34f), c.Armor);
            k.Ball(body, new Vector3(-0.38f, 0.62f, 0), new Vector3(0.3f, 0.22f, 0.34f), c.Armor);

            var cape = k.Pivot(body, "Cape", new Vector3(0, 0.66f, -0.27f * f), new Vector3(10f * f, 0, 0));
            k.Box(cape, new Vector3(0, -0.4f, 0), new Vector3(0.62f, 0.82f, 0.05f), c.Cape);
            k.Box(cape, new Vector3(0, -0.8f, 0), new Vector3(0.64f, 0.06f, 0.06f), c.Trim);
            rig.wobblers.Add(cape);

            var head = k.Pivot(body, "Head", new Vector3(0, 0.86f, 0));
            rig.head = head;
            k.Ball(head, new Vector3(0, 0.1f, 0), Vector3.one * 0.46f, c.Skin);
            k.Ball(head, new Vector3(0, 0.17f, -0.02f * f), new Vector3(0.54f, 0.5f, 0.54f), c.Armor);
            k.Box(head, new Vector3(0, 0.12f, 0.24f * f), new Vector3(0.38f, 0.07f, 0.08f), Palette.Night);
            k.Box(head, new Vector3(0, 0.27f, 0.02f), new Vector3(0.08f, 0.2f, 0.56f), c.Trim);
            var plume = k.Pivot(head, "Plume", new Vector3(0, 0.42f, -0.04f * f));
            k.Pill(plume, new Vector3(0, 0.08f, -0.12f * f), new Vector3(0.12f, 0.22f, 0.12f), c.Cape, new Vector3(-60f * f, 0, 0));
            rig.wobblers.Add(plume);
            if (f < 0)
            {
                rig.eyes.Add(k.Glow(head, new Vector3(-0.1f, 0.12f, -0.28f), new Vector3(0.09f, 0.05f, 0.04f), Palette.Gold));
                rig.eyes.Add(k.Glow(head, new Vector3(0.1f, 0.12f, -0.28f), new Vector3(0.09f, 0.05f, 0.04f), Palette.Gold));
            }

            var arm = k.Pivot(body, "SwordArm", new Vector3(0.42f * f, 0.58f, 0));
            rig.weaponArm = arm;
            k.Pill(arm, new Vector3(0, -0.22f, 0), new Vector3(0.18f, 0.24f, 0.18f), c.Armor);
            k.Ball(arm, new Vector3(0, -0.46f, 0), Vector3.one * 0.17f, Palette.Leather);
            var sword = k.Pivot(arm, "Sword", new Vector3(0, -0.47f, 0));
            k.Box(sword, new Vector3(0, 0, 0.62f * f), new Vector3(0.12f, 0.035f, 0.95f), Palette.Steel, emission: 0.15f);
            k.Box(sword, new Vector3(0, 0, 0.13f * f), new Vector3(0.36f, 0.06f, 0.07f), c.Trim, emission: 0.2f);
            k.Ball(sword, new Vector3(0, 0, -0.1f * f), Vector3.one * 0.09f, c.Trim);

            var shieldArm = k.Pivot(body, "ShieldArm", new Vector3(-0.42f * f, 0.58f, 0));
            rig.offArm = shieldArm;
            k.Pill(shieldArm, new Vector3(0, -0.22f, 0), new Vector3(0.18f, 0.24f, 0.18f), c.Armor);
            var shield = k.Pivot(shieldArm, "Shield", new Vector3(-0.14f * f, -0.3f, 0.06f * f), new Vector3(0, 0, 90));
            k.Can(shield, Vector3.zero, new Vector3(0.6f, 0.04f, 0.6f), c.Tunic);
            k.Ring(shield, new Vector3(0, -0.02f, 0), new Vector3(0.62f, 0.4f, 0.62f), c.Trim);
            k.Ball(shield, new Vector3(0, -0.04f, 0), new Vector3(0.14f, 0.06f, 0.14f), c.Trim);

            rig.leftLeg = Leg(rig.transform, new Vector3(-0.16f, 0.72f, 0), Palette.Leather, Palette.Hex(0x3A2A22), f);
            rig.rightLeg = Leg(rig.transform, new Vector3(0.16f, 0.72f, 0), Palette.Leather, Palette.Hex(0x3A2A22), f);

            k.BlobShadow(rig.transform, 0.6f);
            rig.focus = k.Pivot(rig.transform, "Focus", new Vector3(0, 1.15f, 0));
            if (f > 0)
            {
                rig.weaponRest = new Vector3(-12, 0, -12);
                rig.weaponRaised = new Vector3(-120, 0, -50);
                rig.weaponStruck = new Vector3(35, 35, 55);
            }

            return Finish(rig);
        }

        public CharacterRig Enemy(Transform parent, EnemyDefinition definition)
        {
            // Newer enemies are keyed by id, so a catalogue entry needs no archetype or variant to get its model.
            if (EnemyModels.Has(definition.Id)) return Models.Build(parent, definition.Id);

            switch (definition.Kind)
            {
                // The bosses are built at a person's scale and grown in the build, ring and all.
                case EnemyKind.Hexmother: return Models.Hexmother(parent);
                case EnemyKind.Colossus: return Models.BoneColossus(parent);
                case EnemyKind.ShadeKnight: return Models.ShadeKnight(parent);
            }

            switch (definition.Archetype)
            {
                case Archetype.Undead: return Undead(parent, definition.Variant);
                case Archetype.Humanoid:
                    return definition.Variant == "mirror"
                        ? Knight(parent, KnightColors.Mirror, -1f)
                        : Humanoid(parent, definition.Variant);
                case Archetype.Spirit: return Spirit(parent, definition.Variant);
                case Archetype.Caster: return Caster(parent, definition.Variant);
                case Archetype.Rat: return Rat(parent, definition.Variant);
                case Archetype.Spider: return Spider(parent);
                case Archetype.Bird: return definition.Variant == "penguin" ? Penguin(parent) : Flamingo(parent);
                case Archetype.Brute: return Brute(parent, definition.Variant);
                case Archetype.Cultist: return Cultist(parent);
                case Archetype.Monk: return Monk(parent);
                case Archetype.Gatekeeper:
                {
                    var rig = Galio(parent);
                    if (definition.Variant == "ultimate")
                    {
                        // Ultimate Galio, the secret sixth boss: the Gatekeeper again, taller, every light in him red.
                        var model = GalioModel.Of(rig);
                        if (model != null) model.Wrath = true;
                        rig.transform.localScale *= 1.12f;
                    }

                    return rig;
                }
                default: return Humanoid(parent, "wanderer");
            }
        }

        // ---------- Bipeds ----------

        /// <summary>
        /// The rank and file of the Crypt: an open ribcage round a dark hollow, long bones with
        /// knuckled joints and a grinning skull. Same pivots and size as the other undead; the
        /// shapes merge into one mesh per moving part.
        /// </summary>
        private CharacterRig Skeleton(Transform parent)
        {
            var bone = Palette.Hex(0xEDE6D3);
            var shade = Palette.Hex(0xBDB49C);
            var hollow = Palette.Hex(0x2B1A40);
            var rag = Palette.Hex(0x6E5A4A);
            var k = new EnemyKit();
            var rig = NewRig(parent, "Undead", -1);
            var root = rig.transform;

            var body = k.Pivot(root, "Body", new Vector3(0, 0.72f, 0));
            rig.body = body;
            k.Ball(body, new Vector3(0, 0.43f, 0.02f), new Vector3(0.36f, 0.46f, 0.22f), hollow);
            for (int i = 0; i < 4; i++)
            {
                k.Box(body, new Vector3(0, 0.09f + i * 0.055f, 0.03f), new Vector3(0.12f - i * 0.005f, 0.04f, 0.12f), i % 2 == 0 ? shade : bone);
            }

            for (int i = 0; i < 4; i++)
            {
                var radius = new Vector2(0.25f - i * 0.014f, 0.17f - i * 0.008f);
                k.Arc(body, new Vector3(0, 0.6f - i * 0.1f, 0.01f), radius, 288f, 612f, 14, new Vector2(0.05f, 0.05f), bone, new Vector3(96, 0, 0));
            }

            k.Box(body, new Vector3(0, 0.46f, -0.16f), new Vector3(0.075f, 0.34f, 0.045f), shade, new Vector3(-4, 0, 0));
            k.Box(body, new Vector3(0, 0.66f, 0), new Vector3(0.62f, 0.06f, 0.1f), bone);
            k.Pill(body, new Vector3(0, 0.7f, 0.03f), new Vector3(0.11f, 0.08f, 0.11f), shade);
            k.Block(body, new Vector3(0, 0.02f, 0), new Vector3(0.36f, 0.13f, 0.2f), bone);
            k.Box(body, new Vector3(0.02f, -0.12f, -0.105f), new Vector3(0.2f, 0.24f, 0.035f), rag, new Vector3(4, 0, 3));

            var head = k.Pivot(body, "Head", new Vector3(0, 0.86f, 0));
            rig.head = head;
            k.Ball(head, new Vector3(0, 0.1f, 0.01f), new Vector3(0.47f, 0.44f, 0.48f), bone);
            k.Block(head, new Vector3(0, -0.05f, -0.1f), new Vector3(0.33f, 0.12f, 0.24f), bone);
            k.Box(head, new Vector3(0, -0.12f, -0.09f), new Vector3(0.25f, 0.08f, 0.22f), Palette.Night);
            k.Block(head, new Vector3(0, -0.185f, -0.09f), new Vector3(0.27f, 0.07f, 0.25f), shade, new Vector3(5, 0, 0), 0, 0.025f);
            for (int i = -2; i <= 2; i++)
            {
                k.Box(head, new Vector3(i * 0.05f, -0.122f, -0.205f), new Vector3(0.036f, 0.045f, 0.02f), bone);
            }

            k.Box(head, new Vector3(0, -0.01f, -0.222f), new Vector3(0.045f, 0.055f, 0.02f), Palette.Night, new Vector3(0, 0, 45));
            for (int side = -1; side <= 1; side += 2)
            {
                k.Ball(head, new Vector3(0.105f * side, 0.09f, -0.195f), Vector3.one * 0.155f, Palette.Night);
                k.Box(head, new Vector3(0.11f * side, 0.18f, -0.2f), new Vector3(0.16f, 0.045f, 0.09f), shade, new Vector3(0, 0, 14 * side));
                rig.eyes.Add(_kit.Glow(head, new Vector3(0.1f * side, 0.09f, -0.265f), Vector3.one * 0.06f, Palette.Miss));
            }

            rig.weaponArm = BoneArm(k, body, -1, bone, shade);
            rig.offArm = BoneArm(k, body, 1, bone, shade);
            var hand = k.Pivot(rig.weaponArm, "Hand", new Vector3(0, -0.5f, 0));
            k.Box(hand, new Vector3(0, 0, -0.455f), new Vector3(0.09f, 0.035f, 0.75f), Palette.Hex(0x9C8F7A), emission: 0.1f);
            k.Box(hand, new Vector3(0, 0, -0.08f), new Vector3(0.24f, 0.05f, 0.05f), Palette.Leather);

            rig.leftLeg = BoneLeg(k, root, -1, bone, shade);
            rig.rightLeg = BoneLeg(k, root, 1, bone, shade);
            k.Bake(root, new HashSet<Transform> { body, head, rig.weaponArm, rig.offArm, rig.leftLeg, rig.rightLeg }, _kit.Art.toonBaked);
            Shadow(rig, 0.55f);
            rig.focus = _kit.Pivot(root, "Focus", new Vector3(0, 1.2f, 0));
            return Finish(rig);
        }

        private static Transform BoneArm(EnemyKit k, Transform body, int side, Color bone, Color shade)
        {
            var arm = k.Pivot(body, "Arm", new Vector3(0.38f * side, 0.6f, 0));
            k.Ball(arm, new Vector3(-0.03f * side, 0.02f, 0), Vector3.one * 0.17f, bone);
            k.Pill(arm, new Vector3(0, -0.14f, 0), new Vector3(0.09f, 0.14f, 0.09f), bone);
            k.Ball(arm, new Vector3(0, -0.28f, 0), Vector3.one * 0.13f, shade);
            k.Pill(arm, new Vector3(0, -0.39f, 0), new Vector3(0.08f, 0.11f, 0.08f), bone);
            k.Block(arm, new Vector3(0, -0.51f, 0), new Vector3(0.12f, 0.12f, 0.11f), bone);
            return arm;
        }

        private static Transform BoneLeg(EnemyKit k, Transform root, int side, Color bone, Color shade)
        {
            var leg = k.Pivot(root, "Leg", new Vector3(0.15f * side, 0.72f, 0));
            k.Pill(leg, new Vector3(0, -0.17f, 0), new Vector3(0.11f, 0.17f, 0.11f), bone);
            k.Ball(leg, new Vector3(0, -0.35f, -0.01f), Vector3.one * 0.16f, shade);
            k.Pill(leg, new Vector3(0, -0.51f, 0), new Vector3(0.095f, 0.15f, 0.095f), bone);
            k.Block(leg, new Vector3(0, -0.665f, -0.05f), new Vector3(0.16f, 0.1f, 0.28f), shade);
            return leg;
        }

        private CharacterRig Undead(Transform parent, string variant)
        {
            if (variant == "bone") return Skeleton(parent);
            var k = _kit;
            bool bone = variant == "bone" || variant == "colossus";
            Color skin;
            Color cloth;
            switch (variant)
            {
                case "bone": skin = Palette.Hex(0xEDE6D3); cloth = Palette.Hex(0x6E5A4A); break;
                case "colossus": skin = Palette.Hex(0xD9CBA8); cloth = Palette.Hex(0x3A2B4A); break;
                case "ghoul": skin = Palette.Hex(0x8E7CA8); cloth = Palette.Hex(0x3B3049); break;
                case "vampire": skin = Palette.Hex(0xE8DDE8); cloth = Palette.Hex(0x1C1424); break;
                default: skin = Palette.Hex(0x7FB069); cloth = Palette.Hex(0x4F6D8F); break;
            }

            var rig = NewRig(parent, "Undead", -1);
            var body = k.Pivot(rig.transform, "Body", new Vector3(0, 0.72f, 0));
            rig.body = body;
            if (bone)
            {
                k.Box(body, new Vector3(0, 0.4f, 0), new Vector3(0.5f, 0.5f, 0.28f), skin);
                for (int i = 0; i < 3; i++)
                {
                    k.Box(body, new Vector3(0, 0.25f + i * 0.13f, -0.15f), new Vector3(0.54f, 0.05f, 0.04f), Palette.Hex(0xBDB49C));
                }

                k.Box(body, new Vector3(0, 0.05f, 0), new Vector3(0.12f, 0.3f, 0.12f), skin);
            }
            else
            {
                k.Box(body, new Vector3(0, 0.38f, 0), new Vector3(0.6f, 0.62f, 0.4f), cloth);
                k.Box(body, new Vector3(0.12f, 0.2f, -0.21f), new Vector3(0.2f, 0.16f, 0.02f), skin);
            }

            if (variant == "ghoul") body.localEulerAngles = new Vector3(-18, 0, 0);

            var head = k.Pivot(body, "Head", new Vector3(0, 0.86f, 0));
            rig.head = head;
            float headSize = variant == "baby" ? 0.62f : 0.48f;
            k.Ball(head, new Vector3(0, 0.08f, 0), Vector3.one * headSize, skin);
            if (bone)
            {
                k.Box(head, new Vector3(0, -0.14f, -0.06f), new Vector3(0.3f, 0.12f, 0.3f), skin);
                k.Ball(head, new Vector3(-0.1f, 0.1f, -0.2f), Vector3.one * 0.14f, Palette.Night);
                k.Ball(head, new Vector3(0.1f, 0.1f, -0.2f), Vector3.one * 0.14f, Palette.Night);
                rig.eyes.Add(k.Glow(head, new Vector3(-0.1f, 0.1f, -0.26f), Vector3.one * 0.06f, Palette.Miss));
                rig.eyes.Add(k.Glow(head, new Vector3(0.1f, 0.1f, -0.26f), Vector3.one * 0.06f, Palette.Miss));
            }
            else if (variant == "vampire")
            {
                k.Ball(head, new Vector3(0, 0.22f, 0.04f), new Vector3(0.5f, 0.3f, 0.5f), Palette.Night);
                rig.eyes.Add(k.Glow(head, new Vector3(-0.1f, 0.1f, -0.21f), new Vector3(0.08f, 0.05f, 0.04f), Palette.Heavy));
                rig.eyes.Add(k.Glow(head, new Vector3(0.1f, 0.1f, -0.21f), new Vector3(0.08f, 0.05f, 0.04f), Palette.Heavy));
                k.Box(head, new Vector3(-0.05f, -0.06f, -0.22f), new Vector3(0.03f, 0.06f, 0.02f), Color.white);
                k.Box(head, new Vector3(0.05f, -0.06f, -0.22f), new Vector3(0.03f, 0.06f, 0.02f), Color.white);
                var cape = k.Pivot(body, "Cape", new Vector3(0, 0.7f, 0.2f));
                k.Cone(cape, new Vector3(0, -0.45f, 0.05f), new Vector3(1.1f, 1.0f, 0.3f), Palette.Night);
                k.Cone(cape, new Vector3(0, 0.05f, -0.05f), new Vector3(0.7f, 0.35f, 0.3f), Palette.Health, new Vector3(180, 0, 0));
                rig.wobblers.Add(cape);
            }
            else
            {
                rig.eyes.Add(k.Eye(head, new Vector3(-0.11f, 0.12f, -0.2f * headSize / 0.48f), 0.17f));
                rig.eyes.Add(k.Eye(head, new Vector3(0.12f, 0.08f, -0.2f * headSize / 0.48f), 0.13f));
                k.Box(head, new Vector3(0, -0.1f, -0.22f), new Vector3(0.18f, 0.04f, 0.03f), Palette.Night);
            }

            Color limb = skin;
            rig.weaponArm = Arm(body, new Vector3(-0.38f, 0.6f, 0), limb, bone ? 0.12f : 0.17f);
            if (bone) Blade(rig.weaponArm, Palette.Hex(0x9C8F7A), 0.75f);
            else Claws(rig.weaponArm, skin);
            rig.offArm = Arm(body, new Vector3(0.38f, 0.6f, 0), limb, bone ? 0.12f : 0.17f);
            if (variant == "rot" || variant == "baby") rig.offArm.localEulerAngles = new Vector3(-80, 0, 0);

            rig.leftLeg = Leg(rig.transform, new Vector3(-0.15f, 0.72f, 0), bone ? skin : cloth, Palette.Hex(0x2D2433), -1);
            rig.rightLeg = Leg(rig.transform, new Vector3(0.15f, 0.72f, 0), bone ? skin : cloth, Palette.Hex(0x2D2433), -1);
            Shadow(rig, 0.55f);
            rig.focus = k.Pivot(rig.transform, "Focus", new Vector3(0, 1.2f, 0));
            if (variant == "baby") rig.transform.localScale = Vector3.one * 0.72f;
            // The Bone Colossus opens its ribcage for the Weak Spot.
            if (variant == "colossus") rig.weakSpot = k.Pivot(body, "WeakSpot", new Vector3(0, 0.42f, -0.2f));
            return Finish(rig);
        }

        private CharacterRig Humanoid(Transform parent, string variant)
        {
            var k = _kit;
            Color tunic;
            Color skin = Palette.Skin;
            switch (variant)
            {
                case "rage": tunic = Palette.Hex(0xD64545); skin = Palette.Hex(0xE8A07A); break;
                case "faceless": tunic = Palette.Hex(0x2B2B3A); break;
                case "slasher": tunic = Palette.Hex(0x4A4E57); break;
                case "warden": tunic = Palette.Hex(0x5F6B7A); break;
                case "conman": tunic = Palette.Hex(0x6C4AB6); break;
                default: tunic = Palette.Hex(0x8B6B4A); break;
            }

            var rig = NewRig(parent, "Humanoid", -1);
            var body = k.Pivot(rig.transform, "Body", new Vector3(0, 0.72f, 0));
            rig.body = body;
            float bulk = variant == "warden" ? 1.25f : 1f;
            k.Box(body, new Vector3(0, 0.38f, 0), new Vector3(0.62f * bulk, 0.64f, 0.42f * bulk), tunic);
            k.Box(body, new Vector3(0, 0.12f, 0), new Vector3(0.66f * bulk, 0.08f, 0.46f * bulk), Palette.Leather);

            var head = k.Pivot(body, "Head", new Vector3(0, 0.88f, 0));
            rig.head = head;
            switch (variant)
            {
                case "faceless":
                    k.Ball(head, new Vector3(0, 0.08f, 0.03f), Vector3.one * 0.56f, tunic);
                    k.Cone(head, new Vector3(0, 0.36f, 0.08f), new Vector3(0.5f, 0.4f, 0.5f), tunic, new Vector3(-20, 0, 0));
                    k.Ball(head, new Vector3(0, 0.06f, -0.2f), new Vector3(0.34f, 0.4f, 0.12f), Palette.Hex(0xF4F1EA));
                    break;
                case "rage":
                    k.Ball(head, new Vector3(0, 0.08f, 0), Vector3.one * 0.48f, skin);
                    k.Ball(head, new Vector3(0, 0.16f, 0), new Vector3(0.54f, 0.42f, 0.54f), Palette.SteelDark);
                    k.Cone(head, new Vector3(-0.3f, 0.32f, 0), new Vector3(0.12f, 0.34f, 0.12f), Palette.Hex(0xF1E9D2), new Vector3(0, 0, 35));
                    k.Cone(head, new Vector3(0.3f, 0.32f, 0), new Vector3(0.12f, 0.34f, 0.12f), Palette.Hex(0xF1E9D2), new Vector3(0, 0, -35));
                    rig.eyes.Add(k.Eye(head, new Vector3(-0.1f, 0.05f, -0.2f), 0.13f, Palette.Heavy));
                    rig.eyes.Add(k.Eye(head, new Vector3(0.1f, 0.05f, -0.2f), 0.13f, Palette.Heavy));
                    Brows(head, 0.05f, -0.24f, 25f);
                    break;
                case "warden":
                    k.Box(head, new Vector3(0, 0.1f, 0), new Vector3(0.5f, 0.52f, 0.5f), Palette.SteelDark);
                    k.Box(head, new Vector3(0, 0.1f, -0.26f), new Vector3(0.36f, 0.06f, 0.02f), Palette.Night);
                    rig.eyes.Add(k.Glow(head, new Vector3(-0.09f, 0.1f, -0.275f), new Vector3(0.08f, 0.04f, 0.02f), Palette.Perfect));
                    rig.eyes.Add(k.Glow(head, new Vector3(0.09f, 0.1f, -0.275f), new Vector3(0.08f, 0.04f, 0.02f), Palette.Perfect));
                    break;
                case "conman":
                    k.Ball(head, new Vector3(0, 0.08f, 0), Vector3.one * 0.48f, skin);
                    k.Can(head, new Vector3(0, 0.5f, 0), new Vector3(0.36f, 0.2f, 0.36f), Palette.Night);
                    k.Can(head, new Vector3(0, 0.32f, 0), new Vector3(0.56f, 0.02f, 0.56f), Palette.Night);
                    rig.eyes.Add(k.Eye(head, new Vector3(-0.1f, 0.08f, -0.2f), 0.13f));
                    rig.eyes.Add(k.Eye(head, new Vector3(0.1f, 0.08f, -0.2f), 0.13f));
                    k.Ring(head, new Vector3(0.1f, 0.08f, -0.29f), new Vector3(0.18f, 0.18f, 0.18f), Palette.Gold, new Vector3(90, 0, 0));
                    k.Box(head, new Vector3(0, -0.08f, -0.23f), new Vector3(0.2f, 0.03f, 0.02f), Palette.Night, new Vector3(0, 0, -10));
                    break;
                case "slasher":
                    k.Ball(head, new Vector3(0, 0.08f, 0), Vector3.one * 0.48f, Palette.Hex(0x9AA3AD));
                    k.Box(head, new Vector3(0, -0.12f, -0.02f), new Vector3(0.52f, 0.14f, 0.5f), Palette.Health);
                    rig.eyes.Add(k.Eye(head, new Vector3(-0.1f, 0.1f, -0.2f), 0.12f));
                    rig.eyes.Add(k.Eye(head, new Vector3(0.1f, 0.1f, -0.2f), 0.12f));
                    Brows(head, 0.1f, -0.23f, 20f);
                    break;
                default:
                    k.Ball(head, new Vector3(0, 0.08f, 0), Vector3.one * 0.48f, skin);
                    k.Can(head, new Vector3(0, 0.26f, 0), new Vector3(0.9f, 0.03f, 0.9f), Palette.Hex(0x5C4433));
                    k.Ball(head, new Vector3(0, 0.32f, 0), new Vector3(0.44f, 0.24f, 0.44f), Palette.Hex(0x5C4433));
                    rig.eyes.Add(k.Eye(head, new Vector3(-0.1f, 0.06f, -0.2f), 0.12f));
                    rig.eyes.Add(k.Eye(head, new Vector3(0.1f, 0.06f, -0.2f), 0.12f));
                    break;
            }

            rig.weaponArm = Arm(body, new Vector3(-0.4f * bulk, 0.6f, 0), variant == "faceless" ? tunic : skin, 0.17f);
            switch (variant)
            {
                case "rage": Axe(rig.weaponArm); break;
                case "warden": Mace(rig.weaponArm); break;
                case "conman": Cane(rig.weaponArm); break;
                case "wanderer": Staff(rig.weaponArm, Palette.Torch); break;
                default: Blade(rig.weaponArm, Palette.Steel, variant == "slasher" ? 0.9f : 0.55f); break;
            }

            rig.offArm = Arm(body, new Vector3(0.4f * bulk, 0.6f, 0), variant == "faceless" ? tunic : skin, 0.17f);
            if (variant == "faceless") Blade(rig.offArm, Palette.Steel, 0.5f);
            if (variant == "warden")
            {
                var shield = k.Pivot(rig.offArm, "Shield", new Vector3(0.1f, -0.35f, -0.12f));
                k.Box(shield, Vector3.zero, new Vector3(0.6f, 0.8f, 0.08f), Palette.SteelDark);
                k.Box(shield, new Vector3(0, 0, -0.05f), new Vector3(0.12f, 0.6f, 0.02f), Palette.Gold);
            }

            if (variant == "wanderer")
            {
                var cloak = k.Pivot(body, "Cloak", new Vector3(0, 0.7f, 0.2f));
                k.Box(cloak, new Vector3(0, -0.4f, 0), new Vector3(0.7f, 0.9f, 0.05f), Palette.Hex(0x6B4F35));
                rig.wobblers.Add(cloak);
            }

            Color legs = variant == "conman" ? tunic : Palette.Hex(0x3B3348);
            rig.leftLeg = Leg(rig.transform, new Vector3(-0.16f * bulk, 0.72f, 0), legs, Palette.Hex(0x2A2030), -1);
            rig.rightLeg = Leg(rig.transform, new Vector3(0.16f * bulk, 0.72f, 0), legs, Palette.Hex(0x2A2030), -1);
            Shadow(rig, 0.6f * bulk);
            rig.focus = k.Pivot(rig.transform, "Focus", new Vector3(0, 1.2f, 0));
            return Finish(rig);
        }

        private CharacterRig Caster(Transform parent, string variant)
        {
            var k = _kit;
            Color robe;
            Color orb;
            switch (variant)
            {
                case "shock": robe = Palette.Hex(0x3A5BD9); orb = Palette.Hex(0xFFF36D); break;
                case "hex": robe = Palette.Hex(0x4B1F73); orb = Palette.Hex(0xC59BFF); break;
                case "earth": robe = Palette.Hex(0x5E7D2A); orb = Palette.Hex(0x9BE564); break;
                case "fire": robe = Palette.Hex(0xC0392B); orb = Palette.Hex(0xFF9F1C); break;
                default: robe = Palette.Hex(0x4FA392); orb = Palette.Hex(0xD8FFF6); break;
            }

            var rig = NewRig(parent, "Caster", -1);
            var body = k.Pivot(rig.transform, "Body", new Vector3(0, 0.05f, 0));
            rig.body = body;
            k.Cone(body, new Vector3(0, 0.62f, 0), new Vector3(0.95f, 1.25f, 0.95f), robe);
            k.Box(body, new Vector3(0, 0.82f, -0.21f), new Vector3(0.12f, 0.5f, 0.02f), Palette.Gold, emission: 0.2f);

            var head = k.Pivot(body, "Head", new Vector3(0, 1.38f, 0));
            rig.head = head;
            k.Ball(head, Vector3.zero, Vector3.one * 0.46f, Palette.Skin);
            k.Cone(head, new Vector3(0, -0.26f, -0.12f), new Vector3(0.36f, 0.5f, 0.2f), Palette.Hex(0xF4F1EA), new Vector3(180, 0, 0));
            rig.eyes.Add(k.Eye(head, new Vector3(-0.1f, 0.02f, -0.19f), 0.12f));
            rig.eyes.Add(k.Eye(head, new Vector3(0.1f, 0.02f, -0.19f), 0.12f));
            k.Can(head, new Vector3(0, 0.2f, 0), new Vector3(0.8f, 0.03f, 0.8f), robe);
            var hat = k.Pivot(head, "Hat", new Vector3(0, 0.22f, 0));
            k.Cone(hat, new Vector3(0, 0.38f, 0.06f), new Vector3(0.5f, 0.8f, 0.5f), robe, new Vector3(12, 0, 0));
            k.Ball(hat, new Vector3(0, 0.76f, 0.2f), Vector3.one * 0.09f, orb, emission: 1f);
            rig.wobblers.Add(hat);

            rig.weaponArm = Arm(body, new Vector3(-0.32f, 1.1f, 0), robe, 0.16f);
            rig.castOrigin = Staff(rig.weaponArm, orb);
            // The Earth Wizard's Weak Spot is the gold clasp on its chest.
            if (variant == "earth") rig.weakSpot = k.Pivot(body, "WeakSpot", new Vector3(0, 0.82f, -0.26f));
            rig.offArm = Arm(body, new Vector3(0.32f, 1.1f, 0), robe, 0.16f);
            k.Glow(rig.offArm, new Vector3(0, -0.52f, -0.08f), Vector3.one * 0.12f, orb);

            Shadow(rig, 0.55f);
            rig.focus = k.Pivot(rig.transform, "Focus", new Vector3(0, 1.15f, 0));
            return Finish(rig);
        }

        private CharacterRig Cultist(Transform parent)
        {
            var k = _kit;
            var robe = Palette.Hex(0x1E2A44);
            var rig = NewRig(parent, "Servant", -1);
            var body = k.Pivot(rig.transform, "Body", new Vector3(0, 0.05f, 0));
            rig.body = body;
            k.Cone(body, new Vector3(0, 0.62f, 0), new Vector3(1.0f, 1.25f, 1.0f), robe);
            GateMark(body, new Vector3(0, 0.86f, -0.245f), 0.24f);

            var head = k.Pivot(body, "Head", new Vector3(0, 1.4f, 0));
            rig.head = head;
            k.Ball(head, Vector3.zero, Vector3.one * 0.56f, robe);
            k.Cone(head, new Vector3(0, 0.32f, 0.06f), new Vector3(0.46f, 0.5f, 0.46f), robe, new Vector3(-10, 0, 0));
            k.Ball(head, new Vector3(0, -0.02f, -0.12f), new Vector3(0.4f, 0.42f, 0.36f), Palette.Night);
            rig.eyes.Add(k.Glow(head, new Vector3(-0.09f, 0.02f, -0.3f), new Vector3(0.08f, 0.05f, 0.03f), Palette.GalioGlow));
            rig.eyes.Add(k.Glow(head, new Vector3(0.09f, 0.02f, -0.3f), new Vector3(0.08f, 0.05f, 0.03f), Palette.GalioGlow));

            rig.weaponArm = Arm(body, new Vector3(-0.34f, 1.1f, 0), robe, 0.17f);
            k.Glow(rig.weaponArm, new Vector3(0, -0.55f, -0.1f), Vector3.one * 0.2f, Palette.GalioGlow);
            rig.offArm = Arm(body, new Vector3(0.34f, 1.1f, 0), robe, 0.17f);
            Shadow(rig, 0.55f);
            rig.focus = k.Pivot(rig.transform, "Focus", new Vector3(0, 1.15f, 0));
            return Finish(rig);
        }

        private CharacterRig Monk(Transform parent)
        {
            var k = _kit;
            var robe = Palette.Hex(0xF28C28);
            var rig = NewRig(parent, "Monk", -1);
            var body = k.Pivot(rig.transform, "Body", new Vector3(0, 0.7f, 0));
            rig.body = body;
            k.Box(body, new Vector3(0, 0.36f, 0), new Vector3(0.6f, 0.6f, 0.4f), robe);
            k.Box(body, new Vector3(0, 0.36f, -0.01f), new Vector3(0.66f, 0.12f, 0.42f), Palette.Hex(0xB3261E), new Vector3(0, 0, 25));
            k.Cone(body, new Vector3(0, -0.12f, 0), new Vector3(0.8f, 0.5f, 0.6f), robe, new Vector3(180, 0, 0));

            var head = k.Pivot(body, "Head", new Vector3(0, 0.86f, 0));
            rig.head = head;
            k.Ball(head, new Vector3(0, 0.08f, 0), Vector3.one * 0.5f, Palette.Skin);
            k.Box(head, new Vector3(-0.1f, 0.08f, -0.24f), new Vector3(0.1f, 0.02f, 0.02f), Palette.Night);
            k.Box(head, new Vector3(0.1f, 0.08f, -0.24f), new Vector3(0.1f, 0.02f, 0.02f), Palette.Night);
            k.Box(head, new Vector3(0, -0.06f, -0.24f), new Vector3(0.12f, 0.02f, 0.02f), Palette.Hex(0x8A3B2A));

            rig.weaponArm = Arm(body, new Vector3(-0.38f, 0.58f, 0), Palette.Skin, 0.17f);
            k.Ball(rig.weaponArm, new Vector3(0, -0.5f, 0), Vector3.one * 0.26f, Palette.Hex(0xF4F1EA));
            rig.offArm = Arm(body, new Vector3(0.38f, 0.58f, 0), Palette.Skin, 0.17f);
            k.Ball(rig.offArm, new Vector3(0, -0.5f, 0), Vector3.one * 0.22f, Palette.Hex(0xF4F1EA));
            rig.leftLeg = Leg(rig.transform, new Vector3(-0.15f, 0.7f, 0), robe, Palette.Hex(0x3B2A22), -1);
            rig.rightLeg = Leg(rig.transform, new Vector3(0.15f, 0.7f, 0), robe, Palette.Hex(0x3B2A22), -1);
            Shadow(rig, 0.5f);
            rig.focus = k.Pivot(rig.transform, "Focus", new Vector3(0, 1.15f, 0));
            rig.weaponStruck = new Vector3(85, 0, 0);
            return Finish(rig);
        }

        private CharacterRig Brute(Transform parent, string variant)
        {
            var k = _kit;
            Color skin;
            switch (variant)
            {
                case "cyclops": skin = Palette.Hex(0x6BAF5B); break;
                case "grump": skin = Palette.Hex(0x7E57C2); break;
                default: skin = Palette.Hex(0xB5C95A); break;
            }

            var rig = NewRig(parent, "Brute", -1);
            var body = k.Pivot(rig.transform, "Body", new Vector3(0, 0.6f, 0));
            rig.body = body;
            if (variant == "grump")
            {
                k.Box(body, new Vector3(0, 0.4f, 0), new Vector3(1.15f, 0.85f, 0.85f), skin);
            }
            else
            {
                k.Pill(body, new Vector3(0, 0.55f, 0), new Vector3(1.05f, 0.75f, 0.9f), skin);
            }

            k.Box(body, new Vector3(0, 0.08f, 0), new Vector3(0.95f, 0.3f, 0.8f), Palette.Hex(0x6B4A3A));
            if (variant == "mutant")
            {
                k.Ball(body, new Vector3(0.42f, 0.85f, 0.1f), Vector3.one * 0.42f, skin);
                k.Ball(body, new Vector3(-0.25f, 0.3f, -0.35f), Vector3.one * 0.3f, Palette.Hex(0x98AE45));
            }

            var head = k.Pivot(body, "Head", new Vector3(0, 1.12f, -0.05f));
            rig.head = head;
            k.Ball(head, Vector3.zero, new Vector3(0.62f, 0.56f, 0.6f), skin);
            switch (variant)
            {
                case "cyclops":
                    rig.eyes.Add(k.Eye(head, new Vector3(0, 0.04f, -0.24f), 0.32f));
                    k.Cone(head, new Vector3(0, 0.36f, 0), new Vector3(0.14f, 0.3f, 0.14f), Palette.Hex(0xF1E9D2));
                    k.Box(head, new Vector3(0, -0.19f, -0.26f), new Vector3(0.28f, 0.05f, 0.03f), Palette.Night);
                    break;
                case "grump":
                    rig.eyes.Add(k.Eye(head, new Vector3(-0.12f, 0.02f, -0.26f), 0.15f));
                    rig.eyes.Add(k.Eye(head, new Vector3(0.12f, 0.02f, -0.26f), 0.15f));
                    Brows(head, 0.12f, -0.29f, 28f);
                    k.Box(head, new Vector3(0, -0.16f, -0.28f), new Vector3(0.22f, 0.04f, 0.03f), Palette.Night, new Vector3(0, 0, 0));
                    break;
                default:
                    rig.eyes.Add(k.Eye(head, new Vector3(-0.14f, 0.06f, -0.25f), 0.13f));
                    rig.eyes.Add(k.Eye(head, new Vector3(0.12f, 0.08f, -0.26f), 0.16f));
                    rig.eyes.Add(k.Eye(head, new Vector3(0, 0.22f, -0.22f), 0.11f));
                    break;
            }

            rig.weaponArm = Arm(body, new Vector3(-0.62f, 0.8f, 0), skin, 0.26f, 0.32f);
            if (variant == "cyclops") Club(rig.weaponArm);
            else k.Ball(rig.weaponArm, new Vector3(0, -0.62f, 0), Vector3.one * 0.36f, skin);
            rig.offArm = Arm(body, new Vector3(0.62f, 0.8f, 0), skin, 0.26f, 0.32f);
            k.Ball(rig.offArm, new Vector3(0, -0.62f, 0), Vector3.one * 0.34f, skin);
            rig.leftLeg = Leg(rig.transform, new Vector3(-0.26f, 0.6f, 0), skin, Palette.Hex(0x3B2A22), -1, 0.28f);
            rig.rightLeg = Leg(rig.transform, new Vector3(0.26f, 0.6f, 0), skin, Palette.Hex(0x3B2A22), -1, 0.28f);
            Shadow(rig, 0.8f);
            rig.focus = k.Pivot(rig.transform, "Focus", new Vector3(0, 1.35f, 0));
            rig.ringScale = 1.2f;
            rig.bobSpeed = 1.4f;
            return Finish(rig);
        }

        /// <summary>
        /// Gatekeeper Galio, the den's title boss: built by
        /// <see cref="GalioBuilder"/>, with his own clips on <see cref="GalioModel"/>.
        /// </summary>
        private CharacterRig Galio(Transform parent) => GalioBuilder.Build(_kit, parent).Rig;

        // ---------- Creatures ----------

        private CharacterRig Spirit(Transform parent, string variant)
        {
            var k = _kit;
            var rig = NewRig(parent, "Spirit", -1);
            rig.floating = true;
            var body = k.Pivot(rig.transform, "Body", new Vector3(0, 1.1f, 0));
            rig.body = body;

            if (variant == "demon")
            {
                for (int i = -1; i <= 1; i += 2)
                {
                    var imp = k.Pivot(body, "Imp", new Vector3(0.38f * i, -0.2f, 0));
                    k.Ball(imp, Vector3.zero, new Vector3(0.5f, 0.55f, 0.5f), Palette.Hex(0xE84A5F));
                    k.Cone(imp, new Vector3(-0.13f, 0.3f, 0), new Vector3(0.1f, 0.22f, 0.1f), Palette.Night, new Vector3(0, 0, 20));
                    k.Cone(imp, new Vector3(0.13f, 0.3f, 0), new Vector3(0.1f, 0.22f, 0.1f), Palette.Night, new Vector3(0, 0, -20));
                    rig.eyes.Add(k.Eye(imp, new Vector3(-0.09f, 0.06f, -0.2f), 0.12f));
                    rig.eyes.Add(k.Eye(imp, new Vector3(0.09f, 0.06f, -0.2f), 0.12f));
                    var arm = k.Pivot(imp, "Arm", new Vector3(0.25f * i, 0.05f, 0), new Vector3(0, 0, -130 * i));
                    k.Pill(arm, new Vector3(0, -0.12f, 0), new Vector3(0.08f, 0.13f, 0.08f), Palette.Hex(0xE84A5F));
                    rig.wobblers.Add(imp);
                }

                rig.focus = k.Pivot(rig.transform, "Focus", new Vector3(0, 0.95f, 0));
            }
            else if (variant == "phantom")
            {
                var sheet = Palette.Hex(0xE6E0FF);
                k.Pill(body, new Vector3(0, 0, 0), new Vector3(0.85f, 0.8f, 0.8f), sheet);
                for (int i = -1; i <= 1; i++)
                {
                    k.Ball(body, new Vector3(0.26f * i, -0.72f, 0), new Vector3(0.3f, 0.3f, 0.3f), sheet);
                }

                rig.eyes.Add(k.Ball(body, new Vector3(-0.15f, 0.22f, -0.36f), new Vector3(0.14f, 0.22f, 0.08f), Palette.Night));
                rig.eyes.Add(k.Ball(body, new Vector3(0.15f, 0.22f, -0.36f), new Vector3(0.14f, 0.22f, 0.08f), Palette.Night));
                k.Ball(body, new Vector3(0, -0.05f, -0.38f), new Vector3(0.14f, 0.18f, 0.06f), Palette.Night);
                rig.weaponArm = k.Pivot(body, "Arm", new Vector3(-0.42f, 0.1f, 0));
                k.Pill(rig.weaponArm, new Vector3(0, -0.2f, 0), new Vector3(0.16f, 0.24f, 0.16f), sheet);
                rig.focus = k.Pivot(rig.transform, "Focus", new Vector3(0, 1.1f, 0));
            }
            else
            {
                var core = Palette.Hex(0x9FF5FF);
                k.Glow(body, Vector3.zero, Vector3.one * 0.55f, core);
                k.Ball(body, new Vector3(0, 0, 0.05f), Vector3.one * 0.7f, Palette.Hex(0x3BA7C4), emission: 0.6f);
                rig.eyes.Add(k.Ball(body, new Vector3(-0.12f, 0.08f, -0.32f), new Vector3(0.1f, 0.16f, 0.06f), Palette.Night));
                rig.eyes.Add(k.Ball(body, new Vector3(0.12f, 0.08f, -0.32f), new Vector3(0.1f, 0.16f, 0.06f), Palette.Night));
                for (int i = 0; i < 3; i++)
                {
                    var orbit = k.Pivot(body, "Orbit", Vector3.zero, new Vector3(0, i * 120, 0));
                    k.Glow(orbit, new Vector3(0.6f, 0.1f * i, 0), Vector3.one * 0.12f, core);
                    rig.wobblers.Add(orbit);
                }

                rig.focus = k.Pivot(rig.transform, "Focus", new Vector3(0, 1.1f, 0));
            }

            Shadow(rig, 0.45f);
            rig.bobSpeed = 1.6f;
            return Finish(rig);
        }

        private CharacterRig Rat(Transform parent, string variant)
        {
            var k = _kit;
            Color fur;
            float emission = 0;
            switch (variant)
            {
                case "gold": fur = Palette.Gold; emission = 0.35f; break;
                case "silver": fur = Palette.Hex(0xC0C7D1); emission = 0.15f; break;
                default: fur = Palette.Hex(0x8D6E63); break;
            }

            var rig = NewRig(parent, "Rat", -1);
            var body = k.Pivot(rig.transform, "Body", new Vector3(0, 0.45f, 0));
            rig.body = body;
            k.Ball(body, new Vector3(0, 0, 0.1f), new Vector3(0.95f, 0.7f, 1.3f), fur, emission: emission);
            k.Ball(body, new Vector3(0, -0.08f, -0.2f), new Vector3(0.6f, 0.45f, 0.7f), Palette.Hex(0xE9D8C8), emission: emission * 0.5f);

            var head = k.Pivot(body, "Head", new Vector3(0, 0.15f, -0.62f));
            rig.head = head;
            k.Ball(head, Vector3.zero, new Vector3(0.62f, 0.55f, 0.62f), fur, emission: emission);
            k.Cone(head, new Vector3(0, -0.04f, -0.38f), new Vector3(0.3f, 0.36f, 0.3f), fur, new Vector3(-90, 0, 0), emission);
            k.Ball(head, new Vector3(0, -0.04f, -0.57f), Vector3.one * 0.1f, Palette.Hex(0xFF8FAB));
            k.Ball(head, new Vector3(-0.24f, 0.3f, 0.02f), new Vector3(0.28f, 0.3f, 0.08f), Palette.Hex(0xFF8FAB));
            k.Ball(head, new Vector3(0.24f, 0.3f, 0.02f), new Vector3(0.28f, 0.3f, 0.08f), Palette.Hex(0xFF8FAB));
            rig.eyes.Add(k.Eye(head, new Vector3(-0.13f, 0.1f, -0.22f), 0.14f));
            rig.eyes.Add(k.Eye(head, new Vector3(0.13f, 0.1f, -0.22f), 0.14f));
            k.Box(head, new Vector3(-0.2f, -0.05f, -0.45f), new Vector3(0.3f, 0.01f, 0.01f), Palette.Night, new Vector3(0, 10, 8));
            k.Box(head, new Vector3(0.2f, -0.05f, -0.45f), new Vector3(0.3f, 0.01f, 0.01f), Palette.Night, new Vector3(0, -10, -8));

            var tail = k.Pivot(body, "Tail", new Vector3(0, -0.05f, 0.7f));
            for (int i = 0; i < 4; i++)
            {
                k.Pill(tail, new Vector3(0, 0.08f * i, 0.18f + 0.22f * i), new Vector3(0.07f, 0.14f, 0.07f), Palette.Hex(0xE7A1B0), new Vector3(70 - i * 10, 0, 0));
            }

            rig.wobblers.Add(tail);
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? -0.3f : 0.3f;
                float z = i < 2 ? -0.35f : 0.45f;
                k.Ball(rig.transform, new Vector3(x, 0.1f, z), new Vector3(0.22f, 0.18f, 0.3f), fur);
            }

            rig.weaponArm = null;
            Shadow(rig, 0.75f);
            rig.focus = k.Pivot(rig.transform, "Focus", new Vector3(0, 0.75f, -0.2f));
            rig.ringScale = 0.9f;
            if (variant == "giant") rig.transform.localScale = Vector3.one * 1.3f;
            return Finish(rig);
        }

        private CharacterRig Spider(Transform parent)
        {
            var k = _kit;
            var shell = Palette.Hex(0x3D2B56);
            var rig = NewRig(parent, "Spider", -1);
            var body = k.Pivot(rig.transform, "Body", new Vector3(0, 0.75f, 0));
            rig.body = body;
            k.Ball(body, new Vector3(0, 0.05f, 0.55f), new Vector3(1.1f, 0.9f, 1.1f), shell);
            k.Box(body, new Vector3(0, 0.25f, 0.2f), new Vector3(0.2f, 0.3f, 0.02f), Palette.Heavy, new Vector3(-50, 0, 45), 0.4f);
            k.Ball(body, new Vector3(0, 0, -0.15f), new Vector3(0.75f, 0.6f, 0.7f), Palette.Hex(0x4E3A6B));
            rig.head = body;
            // The red mark on the abdomen is the Oversized Spider's Weak Spot.
            rig.weakSpot = k.Pivot(body, "WeakSpot", new Vector3(0, 0.34f, 0.18f));
            for (int i = 0; i < 6; i++)
            {
                float x = (i % 3 - 1) * 0.15f;
                float y = 0.1f + (i / 3) * 0.13f;
                rig.eyes.Add(k.Glow(body, new Vector3(x, y, -0.48f), Vector3.one * (i / 3 == 0 ? 0.1f : 0.07f), Palette.Heavy));
            }

            k.Cone(body, new Vector3(-0.1f, -0.22f, -0.45f), new Vector3(0.07f, 0.18f, 0.07f), Palette.Hex(0xF4F1EA), new Vector3(180, 0, 0));
            k.Cone(body, new Vector3(0.1f, -0.22f, -0.45f), new Vector3(0.07f, 0.18f, 0.07f), Palette.Hex(0xF4F1EA), new Vector3(180, 0, 0));

            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 4; i++)
                {
                    var leg = k.Pivot(body, "Leg", new Vector3(0.3f * side, 0, -0.25f + i * 0.22f), new Vector3(0, (i - 1.5f) * 22f * side, 0));
                    k.Pill(leg, new Vector3(0.38f * side, 0.18f, 0), new Vector3(0.09f, 0.4f, 0.09f), shell, new Vector3(0, 0, -60 * side));
                    k.Pill(leg, new Vector3(0.8f * side, -0.25f, 0), new Vector3(0.08f, 0.42f, 0.08f), Palette.Hex(0x2A1D3C), new Vector3(0, 0, 25 * side));
                    rig.wobblers.Add(leg);
                }
            }

            rig.weaponArm = null;
            Shadow(rig, 1.0f);
            rig.focus = k.Pivot(rig.transform, "Focus", new Vector3(0, 0.95f, 0));
            rig.ringScale = 1.15f;
            return Finish(rig);
        }

        private CharacterRig Flamingo(Transform parent)
        {
            var k = _kit;
            var pink = Palette.Hex(0xFF7EB6);
            var rig = NewRig(parent, "Flamingo", -1);
            rig.leftLeg = Leg(rig.transform, new Vector3(-0.1f, 0.95f, 0), Palette.Hex(0xE85D9A), Palette.Hex(0xE85D9A), -1, 0.07f);
            rig.rightLeg = Leg(rig.transform, new Vector3(0.1f, 0.95f, 0), Palette.Hex(0xE85D9A), Palette.Hex(0xE85D9A), -1, 0.07f);
            var body = k.Pivot(rig.transform, "Body", new Vector3(0, 1.0f, 0));
            rig.body = body;
            k.Ball(body, new Vector3(0, 0.15f, 0.05f), new Vector3(0.7f, 0.55f, 0.85f), pink);
            k.Ball(body, new Vector3(0, 0.25f, 0.45f), new Vector3(0.35f, 0.25f, 0.4f), Palette.Hex(0xE85D9A));
            k.Pill(body, new Vector3(0, 0.55f, -0.22f), new Vector3(0.14f, 0.32f, 0.14f), pink, new Vector3(-20, 0, 0));

            var head = k.Pivot(body, "Head", new Vector3(0, 0.95f, -0.32f));
            rig.head = head;
            k.Ball(head, Vector3.zero, Vector3.one * 0.32f, pink);
            k.Cone(head, new Vector3(0, -0.06f, -0.24f), new Vector3(0.12f, 0.26f, 0.12f), Palette.Night, new Vector3(-110, 0, 0));
            k.Box(head, new Vector3(0, 0.06f, 0), new Vector3(0.36f, 0.08f, 0.36f), Palette.Night);
            var band = k.Pivot(head, "Band", new Vector3(0, 0.06f, 0.18f));
            k.Box(band, new Vector3(0.05f, -0.06f, 0.18f), new Vector3(0.05f, 0.03f, 0.34f), Palette.Night, new Vector3(-30, 10, 0));
            k.Box(band, new Vector3(-0.05f, -0.1f, 0.16f), new Vector3(0.05f, 0.03f, 0.3f), Palette.Night, new Vector3(-40, -10, 0));
            rig.wobblers.Add(band);
            rig.eyes.Add(k.Eye(head, new Vector3(-0.08f, 0.07f, -0.12f), 0.09f));
            rig.eyes.Add(k.Eye(head, new Vector3(0.08f, 0.07f, -0.12f), 0.09f));

            rig.weaponArm = k.Pivot(body, "Wing", new Vector3(-0.34f, 0.25f, 0));
            k.Ball(rig.weaponArm, new Vector3(0, -0.18f, 0), new Vector3(0.14f, 0.4f, 0.3f), Palette.Hex(0xE85D9A));
            var katana = k.Pivot(rig.weaponArm, "Katana", new Vector3(0, -0.4f, 0));
            k.Box(katana, new Vector3(0, 0, -0.45f), new Vector3(0.05f, 0.025f, 0.8f), Palette.Steel, emission: 0.2f);
            k.Box(katana, new Vector3(0, 0, -0.02f), new Vector3(0.12f, 0.05f, 0.04f), Palette.Gold);
            Shadow(rig, 0.45f);
            rig.focus = k.Pivot(rig.transform, "Focus", new Vector3(0, 1.4f, 0));
            return Finish(rig);
        }

        private CharacterRig Penguin(Transform parent)
        {
            var k = _kit;
            var black = Palette.Hex(0x1F2430);
            var orange = Palette.Hex(0xFF9F1C);
            var rig = NewRig(parent, "Penguin", -1);
            var body = k.Pivot(rig.transform, "Body", new Vector3(0, 0.1f, 0));
            rig.body = body;
            k.Ball(body, new Vector3(0, 0.8f, 0), new Vector3(1.15f, 1.45f, 1.0f), black);
            k.Ball(body, new Vector3(0, 0.72f, -0.18f), new Vector3(0.9f, 1.15f, 0.7f), Palette.Hex(0xF4F1EA));
            var head = k.Pivot(body, "Head", new Vector3(0, 1.42f, -0.1f));
            rig.head = head;
            rig.eyes.Add(k.Eye(head, new Vector3(-0.16f, 0.06f, -0.3f), 0.16f));
            rig.eyes.Add(k.Eye(head, new Vector3(0.16f, 0.06f, -0.3f), 0.16f));
            k.Cone(head, new Vector3(0, -0.1f, -0.42f), new Vector3(0.2f, 0.26f, 0.14f), orange, new Vector3(-90, 0, 0));
            rig.weaponArm = k.Pivot(body, "Flipper", new Vector3(-0.56f, 1.05f, 0), new Vector3(0, 0, 15));
            k.Ball(rig.weaponArm, new Vector3(0, -0.35f, 0), new Vector3(0.16f, 0.6f, 0.36f), black);
            rig.offArm = k.Pivot(body, "Flipper", new Vector3(0.56f, 1.05f, 0), new Vector3(0, 0, -15));
            k.Ball(rig.offArm, new Vector3(0, -0.35f, 0), new Vector3(0.16f, 0.6f, 0.36f), black);
            k.Ball(rig.transform, new Vector3(-0.22f, 0.06f, -0.18f), new Vector3(0.3f, 0.1f, 0.4f), orange);
            k.Ball(rig.transform, new Vector3(0.22f, 0.06f, -0.18f), new Vector3(0.3f, 0.1f, 0.4f), orange);
            Shadow(rig, 0.7f);
            rig.focus = k.Pivot(rig.transform, "Focus", new Vector3(0, 1.1f, 0));
            rig.transform.localScale = Vector3.one * 1.2f;
            rig.ringScale = 1.15f;
            rig.weaponRaised = new Vector3(0, 0, -110);
            rig.weaponStruck = new Vector3(0, 0, 60);
            return Finish(rig);
        }

        // ---------- Parts ----------

        /// <summary>
        /// Galio's gate rune, worn by his servants: two posts under a pointed
        /// arch with a keyhole, in his ember light. One shared mesh, one renderer.
        /// </summary>
        private void GateMark(Transform pivot, Vector3 at, float size)
        {
            var go = new GameObject("GateMark");
            go.transform.SetParent(pivot, false);
            go.transform.localPosition = at;
            go.transform.localScale = Vector3.one * size;
            go.AddComponent<MeshFilter>().sharedMesh = GalioShapes.GateMark;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _kit.Art.toonBaked;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }

        private CharacterRig NewRig(Transform parent, string name, float facing)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rig = go.AddComponent<CharacterRig>();
            rig.facing = facing;
            return rig;
        }

        /// <summary>Scales a rig up into a boss; the timing ring grows with it.</summary>
        private static CharacterRig Giant(CharacterRig rig, float scale, float ringScale)
        {
            rig.transform.localScale = Vector3.one * scale;
            rig.ringScale = ringScale;
            return rig;
        }

        private static CharacterRig Finish(CharacterRig rig)
        {
            if (rig.focus == null) rig.focus = rig.transform;
            rig.Initialise();
            return rig;
        }

        private void Shadow(CharacterRig rig, float radius) => _kit.BlobShadow(rig.transform, radius);

        private Transform Arm(Transform body, Vector3 shoulder, Color color, float thickness, float length = 0.25f)
        {
            var arm = _kit.Pivot(body, "Arm", shoulder);
            _kit.Pill(arm, new Vector3(0, -length, 0), new Vector3(thickness, length, thickness), color);
            return arm;
        }

        private Transform Leg(Transform root, Vector3 hip, Color color, Color boot, float facing, float thickness = 0.2f)
        {
            // A capsule scaled to y = length is 2 * length tall, so this one reaches the floor.
            float length = hip.y * 0.5f;
            var leg = _kit.Pivot(root, "Leg", hip);
            _kit.Pill(leg, new Vector3(0, -length, 0), new Vector3(thickness, length, thickness), color);
            _kit.Box(leg, new Vector3(0, -hip.y + 0.07f, 0.05f * facing), new Vector3(thickness * 1.15f, 0.14f, thickness * 1.5f), boot);
            return leg;
        }

        private void Brows(Transform head, float y, float z, float angle)
        {
            _kit.Box(head, new Vector3(-0.1f, y + 0.1f, z), new Vector3(0.14f, 0.035f, 0.03f), Palette.Night, new Vector3(0, 0, -angle));
            _kit.Box(head, new Vector3(0.1f, y + 0.1f, z), new Vector3(0.14f, 0.035f, 0.03f), Palette.Night, new Vector3(0, 0, angle));
        }

        private void Blade(Transform arm, Color color, float length)
        {
            var hand = _kit.Pivot(arm, "Hand", new Vector3(0, -0.5f, 0));
            _kit.Box(hand, new Vector3(0, 0, -length * 0.5f - 0.08f), new Vector3(0.09f, 0.03f, length), color, emission: 0.1f);
            _kit.Box(hand, new Vector3(0, 0, -0.06f), new Vector3(0.22f, 0.05f, 0.05f), Palette.Leather);
        }

        private void Claws(Transform arm, Color skin)
        {
            var hand = _kit.Pivot(arm, "Hand", new Vector3(0, -0.5f, 0));
            _kit.Ball(hand, Vector3.zero, Vector3.one * 0.18f, skin);
            for (int i = -1; i <= 1; i++)
            {
                _kit.Cone(hand, new Vector3(0.06f * i, -0.08f, -0.08f), new Vector3(0.05f, 0.16f, 0.05f), Palette.Hex(0xF1E9D2), new Vector3(-130, 0, 0));
            }
        }

        private void Axe(Transform arm)
        {
            var hand = _kit.Pivot(arm, "Axe", new Vector3(0, -0.5f, 0));
            _kit.Can(hand, new Vector3(0, 0, -0.4f), new Vector3(0.07f, 0.45f, 0.07f), Palette.Wood, new Vector3(90, 0, 0));
            _kit.Box(hand, new Vector3(0, 0.12f, -0.78f), new Vector3(0.05f, 0.36f, 0.28f), Palette.Steel, emission: 0.1f);
        }

        private void Mace(Transform arm)
        {
            var hand = _kit.Pivot(arm, "Mace", new Vector3(0, -0.5f, 0));
            _kit.Can(hand, new Vector3(0, 0, -0.32f), new Vector3(0.07f, 0.35f, 0.07f), Palette.SteelDark, new Vector3(90, 0, 0));
            _kit.Ball(hand, new Vector3(0, 0, -0.7f), Vector3.one * 0.26f, Palette.SteelDark);
            for (int i = 0; i < 4; i++)
            {
                _kit.Cone(hand, new Vector3(0, 0, -0.7f), new Vector3(0.08f, 0.42f, 0.08f), Palette.Steel, new Vector3(i * 45, 90, 0));
            }
        }

        private void Cane(Transform arm)
        {
            var hand = _kit.Pivot(arm, "Cane", new Vector3(0, -0.5f, 0));
            _kit.Can(hand, new Vector3(0, 0, -0.38f), new Vector3(0.05f, 0.4f, 0.05f), Palette.Night, new Vector3(90, 0, 0));
            _kit.Ball(hand, new Vector3(0, 0, -0.02f), Vector3.one * 0.1f, Palette.Gold, emission: 0.3f);
        }

        private void Club(Transform arm)
        {
            var hand = _kit.Pivot(arm, "Club", new Vector3(0, -0.62f, 0));
            _kit.Pill(hand, new Vector3(0, 0, -0.5f), new Vector3(0.22f, 0.5f, 0.22f), Palette.Wood, new Vector3(90, 0, 0));
            _kit.Ball(hand, new Vector3(0, 0, -0.95f), Vector3.one * 0.36f, Palette.Wood);
        }

        /// <summary>A staff with a glowing orb; returns the orb, where spells start.</summary>
        private Transform Staff(Transform arm, Color orb)
        {
            var hand = _kit.Pivot(arm, "Staff", new Vector3(0, -0.5f, 0));
            _kit.Can(hand, new Vector3(0, 0.3f, 0), new Vector3(0.06f, 0.75f, 0.06f), Palette.Wood);
            _kit.Glow(hand, new Vector3(0, 1.1f, 0), Vector3.one * 0.2f, orb);
            _kit.Ring(hand, new Vector3(0, 1.1f, 0), new Vector3(0.3f, 0.3f, 0.3f), Palette.Gold, new Vector3(90, 0, 0));
            return _kit.Pivot(hand, "Orb", new Vector3(0, 1.1f, 0));
        }
    }
}
