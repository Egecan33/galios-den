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
    public sealed partial class CastBuilder
    {
        private readonly ModelKit _kit;
        private HeroModelFactory _heroes;
        private EnemyModels _models;

        /// <summary>The kit of shapes and materials everything in the cast is made with.</summary>
        public ModelKit Kit => _kit;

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
            FigureCache.Building = definition.Id;
            try
            {
                return Make(parent, definition);
            }
            finally
            {
                FigureCache.Building = null;
            }
        }

        private CharacterRig Make(Transform parent, EnemyDefinition definition)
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
                        ? Better(parent)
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

        /// <summary>
        /// Gatekeeper Galio, the den's title boss: built by
        /// <see cref="GalioBuilder"/>, with his own clips on <see cref="GalioModel"/>.
        /// </summary>
        private CharacterRig Galio(Transform parent) => GalioBuilder.Build(_kit, parent).Rig;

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

        private static CharacterRig Finish(CharacterRig rig)
        {
            if (rig.focus == null) rig.focus = rig.transform;
            rig.Initialise();
            return rig;
        }

        private void Shadow(CharacterRig rig, float radius) => _kit.BlobShadow(rig.transform, radius);

        private Transform Leg(Transform root, Vector3 hip, Color color, Color boot, float facing, float thickness = 0.2f)
        {
            // A capsule scaled to y = length is 2 * length tall, so this one reaches the floor.
            float length = hip.y * 0.5f;
            var leg = _kit.Pivot(root, "Leg", hip);
            _kit.Pill(leg, new Vector3(0, -length, 0), new Vector3(thickness, length, thickness), color);
            _kit.Box(leg, new Vector3(0, -hip.y + 0.07f, 0.05f * facing), new Vector3(thickness * 1.15f, 0.14f, thickness * 1.5f), boot);
            return leg;
        }
    }
}
