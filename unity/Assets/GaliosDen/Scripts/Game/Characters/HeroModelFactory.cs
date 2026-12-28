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
        // The heirs' palette (sRGB material targets): silver-lavender plate, mulberry, cobalt, navy, ochre, copper, gold, magic teal.
        private static readonly Color Mulberry = Palette.Hex(0x8C2A56);
        private static readonly Color Cobalt = Palette.Hex(0x4055BD);
        private static readonly Color Navy = Palette.Hex(0x282744);
        private static readonly Color Ochre = Palette.Hex(0xAF793F);
        private static readonly Color Copper = Palette.Hex(0xAA6546);
        private static readonly Color Teal = Palette.Hex(0x47D6D6);

        // Shared materials of the hero kit.
        private static readonly Color Steel = Palette.Hex(0xB4A6BA);
        private static readonly Color SteelLight = Palette.Hex(0xCEC2D4);
        private static readonly Color SteelDark = Palette.Hex(0x7A6C84);
        private static readonly Color Blade = Palette.Steel;
        private static readonly Color BladeDark = Palette.SteelDark;
        private static readonly Color Gold = Palette.Hex(0xEDAF44);
        private static readonly Color GoldDark = Palette.Hex(0xB57E26);
        private static readonly Color Leather = Palette.Leather;
        private static readonly Color LeatherDark = Palette.Hex(0x3A2A22);
        private static readonly Color Wood = Palette.Hex(0x8A5A36);
        private static readonly Color WoodDark = Palette.Hex(0x5E3B24);
        private static readonly Color Ivory = Palette.Hex(0xF1E9D2);
        private static readonly Color EyeWhite = Palette.Hex(0xF7F4EE);
        private static readonly Color Pupil = Palette.Hex(0x15101A);
        private static readonly Color Mouth = Palette.Hex(0x5A2630);

        /// <summary>What on a hero is metal: steel shines fully, gold a little less, so it stays a warm colour.</summary>
        static HeroModelFactory()
        {
            HeroKit.Shine(1f, Steel, SteelLight, SteelDark, Blade, BladeDark, Copper);
            HeroKit.Shine(0.8f, Gold, GoldDark);
        }

        /// <summary>The head's ball: centre height in head space and radius.</summary>
        private const float HeadCentre = 0.12f;
        private const float HeadRadius = 0.25f;

        /// <summary>Giant and Tiny scale the whole rig from the feet, so both keep the ground.</summary>
        private const float GiantScale = 1.35f;
        private const float TinyScale = 0.65f;

        /// <summary>Heads are drawn large, about a third of the figure with the headgear; the brute's body is bigger, so its head less so.</summary>
        private static float ClassHead(HeroClassId heroClass) => heroClass == HeroClassId.Brute ? 1.08f : 1.15f;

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

        public HeroModel Build(Transform parent, HeroSpec spec) => Build(parent, spec, false);

        /// <summary>
        /// The same heir for a picture of the face: a helmet that hides it stays off, with all the hair it covered, and
        /// nothing below the chest is built, which takes a third of the time.
        /// </summary>
        public HeroModel BuildBust(Transform parent, HeroSpec spec) => Build(parent, spec, true);

        private HeroModel Build(Transform parent, HeroSpec spec, bool bust)
        {
            var go = new GameObject("Hero_" + spec.HeroClass);
            go.transform.SetParent(parent, false);
            var rig = go.AddComponent<CharacterRig>();
            rig.facing = 1f;
            var f = new Frame(spec, rig, new HeroKit()) { Bust = bust };

            // Every prop finds its place first, so the body and the outfit can make room for it.
            PlaceGenes(f);
            Skeleton(f);
            Head(f);
            // The outfit and its overlays wear the composed palette; skin, hair and the crest colour stay the family's.
            f.Kit.Filter = DyeFilter(f);
            switch (spec.HeroClass)
            {
                case HeroClassId.Duelist: Duelist(f); break;
                case HeroClassId.Brute: Brute(f); break;
                case HeroClassId.Alchemist: Alchemist(f); break;
                case HeroClassId.Bard: Bard(f); break;
                default: Knight(f); break;
            }

            if (f.T.Cape == CapeStyle.Grand && (spec.HeroClass == HeroClassId.Alchemist || spec.HeroClass == HeroClassId.Bard)) GrandCapelet(f);
            Wear(f);
            f.Kit.Filter = null;

            Beard(f);
            Genes(f);

            bool mirrored = spec.Has(GeneId.MirrorHanded);
            if (mirrored) Mirror(f);

            // The Echo Blade's afterimage copies the weapon alone, so the weapon gets its own mesh.
            if (spec.Has(GeneId.EchoBlade) && f.SparkPivot != null) f.Groups.Add(f.SparkPivot.parent);
            int shapes = f.Kit.ShapeCount;
            if (bust) f.Kit.CutBelow = f.Hip + f.NeckY - 0.62f;
            f.Kit.Bake(rig.transform, f.Groups, _kit.Art.toonBaked, mirrored);

            var model = go.AddComponent<HeroModel>();
            // The ghost, the particle streams and the glows are not baked: they fade and billboard.
            Extras(f, model, mirrored);

            var actions = new HeroActions(f.Moves, mirrored, f.OudMount, f.EyesPivot)
            {
                Idle = f.T.Motion,
                Stance = StanceFor(f),
            };
            rig.actions = actions;
            model.SetActions(actions);

            _kit.BlobShadow(rig.transform, 0.42f + f.TorsoW * 0.32f);
            rig.focus = f.Kit.Pivot(rig.transform, "Focus", new Vector3(0, f.Hip + f.T.Hover + 0.45f, 0));
            IdleLife(f);
            Hover(f);

            if (!Mathf.Approximately(f.T.Scale, 1f)) rig.transform.localScale = Vector3.one * f.T.Scale;

            rig.Initialise();
            model.Initialise(rig, spec, mirrored, shapes);
            model.SetGear(new HeroGear(model, Fit(f, mirrored), _kit.Art));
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
                // A fallen heir loses the living heirs' warm edge light for a cold one.
                block.SetColor(RimColorId, ShadeTint);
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

            /// <summary>The crest a little darker: the bevelled edges of capes in the family colour.</summary>
            public readonly Color CrestShade;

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

            /// <summary>Built for a picture of the face only (<see cref="BuildBust"/>).</summary>
            public bool Bust;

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

            // The composed genes and combos, highest priority first, and where each prop went.
            public readonly List<GeneLook> Rows = new List<GeneLook>();
            public readonly GeneLook T;
            public readonly List<Placement> Placed = new List<Placement>();
            public int Badges;
            public bool Gloved;
            public bool PlumeOff;
            public bool HatOff;
            public bool NoPauldrons;

            /// <summary>Body props are drawn larger on a tiny heir and smaller on a giant, so they read the same.</summary>
            public float PropScale = 1f;

            /// <summary>How many baked meshes this heir may have; past it, sways and floaters are baked still.</summary>
            public int MaxGroups = 13;

            public Transform Lantern;
            public Transform LampAt;
            public Color LampColor = Palette.Hex(0xFFC870);
            public readonly List<Transform> Floaters = new List<Transform>();
            public readonly List<FxEmitter> Emitters = new List<FxEmitter>();

            // The family's face: the same for every heir of the bloodline.
            public readonly int FamilyNose;
            public readonly int FamilyEars;

            /// <summary>The family's resting brow angle, 0 (soft) to 1 (stern).</summary>
            public readonly float FamilyBrow;

            public Frame(HeroSpec spec, CharacterRig rig, HeroKit kit)
            {
                Spec = spec;
                Rig = rig;
                Kit = kit;
                T = Compose(spec, Rows);
                var look = spec.Look;
                var genes = spec.Genes ?? new GeneId[0];
                Skin = HeroLooks.SkinFor(look, genes);
                SkinShade = Color.Lerp(Skin, Palette.Hex(0x6B2E2A), 0.18f);
                Blush = Color.Lerp(Skin, Palette.Hex(0xFF5A6A), 0.32f);
                Hair = HeroLooks.HairFor(look, genes, spec.Age);
                Brow = Color.Lerp(Hair, Palette.Hex(0x1A1418), 0.25f);
                Eyes = HeroLooks.EyesFor(look, genes);
                Crest = HeroLooks.CrestClothFor(look);
                CrestDark = Color.Lerp(Crest, Palette.Night, 0.45f);
                CrestShade = Color.Lerp(Crest, Palette.Night, 0.22f);
                Cloth = HeroLooks.ClassColor(spec.HeroClass);
                Style = HeroLooks.Style(look);
                BeardStyle = T.Beard >= 0 ? (BeardStyle)T.Beard : HeroLooks.Beard(look);
                HandColor = Skin;
                // A little personality from the dice that are already rolled: brows, mouth.
                Expression = ((look.eyeColor * 7 + look.hairStyle * 3 + look.skinTone) % 5) / 4f;
                FamilyNose = look.crestColor % 4;
                FamilyEars = (look.crestColor / 2) % 3;
                FamilyBrow = ((look.crestColor * 3 + 1) % 5) / 4f;
                HeadScale = T.Head * ClassHead(spec.HeroClass);
                PropScale = T.Scale < 0.9f ? 1.15f : T.Scale > 1.1f ? 0.92f : 1f;
                NoPauldrons = T.NoPauldrons;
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
                    f.Hip = 0.64f; f.LegT = 0.25f; f.LegX = 0.21f; f.TorsoW = 0.9f; f.TorsoD = 0.56f;
                    f.ShoulderX = 0.62f; f.ShoulderY = 0.6f; f.ArmT = 0.25f; f.ArmLen = 0.25f; f.NeckY = 0.86f;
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

            // The composed genes bend the class body: multipliers already clamped, so three genes stay a person.
            var t = f.T;
            f.Hip *= t.Height;
            f.TorsoW *= t.Bulk;
            f.TorsoD *= Mathf.Lerp(1f, t.Bulk, 0.85f);
            f.ShoulderX *= Mathf.Lerp(1f, t.Bulk, 0.8f) * t.Shoulders;
            f.ArmT *= t.Arms;
            f.ArmLen *= t.Reach;
            f.LegT *= t.Legs;
            f.LegX *= t.Stance * Mathf.Lerp(1f, t.Bulk, 0.5f);
            f.Belly = t.Belly;
            if (t.Belly > 0f) f.TorsoW *= 1f + t.Belly * 0.45f;
            // A shrug lifts the shoulders and sinks the head into them.
            f.ShoulderY += t.Shrug;
            f.NeckY -= t.Shrug * 0.7f;

            f.BeltRx = f.TorsoW * 0.5f + f.Belly * 0.4f;
            f.BeltRz = f.TorsoD * 0.5f + f.Belly;

            var k = f.Kit;
            var root = f.Rig.transform;
            f.Body = k.Pivot(root, "Body", new Vector3(0, f.Hip, 0));
            f.Rig.body = f.Body;
            f.Groups.Add(f.Body);

            // The head juts forward and rests tilted for the genes that say so; the rig keeps that rest pose.
            f.Head = k.Pivot(f.Body, "Head", new Vector3(0, f.NeckY, t.HeadForward), new Vector3(t.HeadPitch, 0, -t.HeadRoll));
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
            // Worn boots take the place of these.
            k.Layer = HideLayer.Boots;
            // The ankle sits over the leg and the toe reaches forward; on tiptoe (or adrift) heels up, toes pointed down.
            float tip = f.T.Gait == Gait.Tiptoe ? 30f : f.T.Gait == Gait.Float ? 50f : 0f;
            var at = new Vector3(0, floor + Mathf.Sin(tip * Mathf.Deg2Rad) * w * 0.95f, w * 0.34f * Mathf.Cos(tip * Mathf.Deg2Rad));
            var turn = new Vector3(tip, 0, 0);
            k.Custom(leg, SculptMeshes.Sole, at, new Vector3(w * 1.42f, 0.042f, w * 2.0f), LeatherDark, turn);
            k.Custom(leg, SculptMeshes.Shoe, at + Quaternion.Euler(turn) * new Vector3(0, 0.03f, 0), new Vector3(w * 1.36f, 0.2f, w * 1.92f), boot, turn);
            // The leg of a high boot rises out of the ankle, so the two never run through each other.
            if (shaft > 0.14f) k.Custom(leg, BootShaft, new Vector3(0, floor + 0.155f + shaft * 0.5f, 0), new Vector3(w * 1.24f, shaft - 0.06f, w * 1.24f), boot);
            // A strap where the ankle bends covers the seam between foot and leg.
            if (shaft > 0.14f) k.Can(leg, new Vector3(0, floor + 0.208f, -0.01f), new Vector3(w * 1.24f, 0.016f, w * 1.24f), Color.Lerp(boot, LeatherDark, 0.6f));
            if (cuff.HasValue) k.Custom(leg, BootCuff, new Vector3(0, floor + 0.1f + shaft, 0), new Vector3(w * 1.46f, 0.09f, w * 1.46f), cuff.Value);
            k.Layer = 0;
        }

        /// <summary>A boot's leg, one unit wide and high: a little waist over the ankle, wider at the top.</summary>
        private static Mesh BootShaft => ShapeMeshes.Lathe("GD_HeroBootShaft", new[]
        {
            new Vector2(0.38f, -0.5f), new Vector2(0.44f, -0.42f), new Vector2(0.455f, -0.2f), new Vector2(0.485f, 0.15f), new Vector2(0.52f, 0.5f),
        }, 14, false);

        /// <summary>A turned-down cuff, one unit wide and high, thicker at its lower edge.</summary>
        private static Mesh BootCuff => ShapeMeshes.Lathe("GD_HeroBootCuff", new[]
        {
            new Vector2(0.43f, -0.5f), new Vector2(0.49f, -0.48f), new Vector2(0.5f, -0.3f), new Vector2(0.47f, 0.25f), new Vector2(0.45f, 0.47f), new Vector2(0.38f, 0.5f),
        }, 16, false);

        /// <summary>The upper arm and elbow in one colour; sleeves and pads are the outfit's.</summary>
        private static void UpperArm(Frame f, Transform arm, Color color, float thickness)
        {
            f.Kit.Pill(arm, new Vector3(0, -f.ArmLen, 0), new Vector3(thickness, f.ArmLen, thickness), color);
        }

        /// <summary>
        /// A hand: a fist, gloved or bare, or bandaged for Butterfingers. <paramref name="grip"/> turns it to what it
        /// holds: 0 for a blade that points forward, 90 for a haft that goes on from the arm.
        /// </summary>
        private static void Hand(Frame f, Transform hand, Color glove, float grip = 0f)
        {
            var k = f.Kit;
            float s = f.HandSize * f.T.Hands;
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
            // A fist closed round whatever it holds: the back of the hand to the outside, four fingers rolled under, a thumb over them.
            int side = hand == f.WeaponHand ? 1 : -1;
            var fist = k.Pivot(hand, "Fist", Vector3.zero, new Vector3(grip, 0, 0));
            var knuckle = Color.Lerp(glove, Palette.Hex(0x4A2030), 0.14f);
            k.Ball(fist, new Vector3(0.05f * side * s, 0.1f * s, 0), new Vector3(0.94f, 1f, 1.08f) * s, glove);
            for (int i = 0; i < 4; i++)
            {
                float z = (i - 1.5f) * 0.255f * s;
                float full = (i == 0 || i == 3 ? 0.27f : 0.3f) * s;
                k.Stroke(fist, new[]
                {
                    new Vector4(0.42f * side * s, 0.06f * s, z, full), new Vector4(0.42f * side * s, -0.3f * s, z, full),
                    new Vector4(0.06f * side * s, -0.5f * s, z, full), new Vector4(-0.34f * side * s, -0.26f * s, z, full * 0.92f),
                }, 1f, Vector3.forward, i % 2 == 0 ? glove : knuckle, 0f, 2, 6);
            }

            k.Stroke(fist, new[]
            {
                new Vector4(-0.1f * side * s, 0.36f * s, 0.42f * s, 0.34f * s), new Vector4(-0.42f * side * s, 0.12f * s, 0.46f * s, 0.32f * s),
                new Vector4(-0.46f * side * s, -0.16f * s, 0.2f * s, 0.24f * s),
            }, 1f, Vector3.up, glove, 0f, 2, 6);
        }

        /// <summary>
        /// Registers a hanging part: it gets its own spring and its own baked
        /// mesh while the heir's mesh budget lasts. Past it the part is baked
        /// still into its parent, so a crowded heir keeps its draw calls.
        /// </summary>
        private static void Sway(Frame f, Transform bone, float amplitude, float frequency, float inertia)
        {
            if (f.Groups.Count >= f.MaxGroups) return;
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

        /// <summary>The rig's idle from the class, scaled by the composed genes.</summary>
        private static void IdleLife(Frame f)
        {
            var rig = f.Rig;
            var t = f.T;
            rig.breathRate = 0.3f * t.Breath;
            rig.breathDepth = (f.Spec.HeroClass == HeroClassId.Brute ? 0.045f : 0.032f) * t.BreathDepth;
            rig.lookAround = 11f * t.LookAround;
            rig.weightShift = 0.014f * t.Shift;
            rig.bobAmplitude = 0.018f * t.BobAmount;
            rig.bobSpeed = (f.Spec.HeroClass == HeroClassId.Brute ? 0.9f : 1.1f) * t.BobSpeed;
            rig.hunch += t.Lean;
        }

        /// <summary>The standing offsets the genes give the legs and hips, held under every clip.</summary>
        private static RigPose StanceFor(Frame f)
        {
            var t = f.T;
            var pose = new RigPose();
            float splay = t.Splay;
            float toes = 0f;
            if (t.Gait == Gait.Pigeon) toes = 16f;
            if (t.Gait == Gait.Planted) splay += 3f;
            pose.LeftLeg = new Vector3(0, toes, -splay);
            pose.RightLeg = new Vector3(0, -toes, splay);
            pose.BodyEuler = new Vector3(0, 0, t.Hips);
            if (t.Gait == Gait.Float)
            {
                // Adrift: legs trail a little behind.
                pose.LeftLeg += new Vector3(-12, 0, -3);
                pose.RightLeg += new Vector3(-6, 0, 3);
            }

            return pose;
        }

        /// <summary>Ghost-Touched: the body and legs float clear of the ground; the shadow stays down.</summary>
        private static void Hover(Frame f)
        {
            float hover = f.T.Hover;
            if (hover <= 0f) return;
            var up = new Vector3(0, hover, 0);
            f.Body.localPosition += up;
            if (f.Rig.leftLeg != null) f.Rig.leftLeg.localPosition += up;
            if (f.Rig.rightLeg != null) f.Rig.rightLeg.localPosition += up;
        }
    }
}
