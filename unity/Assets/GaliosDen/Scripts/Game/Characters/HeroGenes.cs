using System;
using System.Collections.Generic;
using GaliosDen.Core.Lineage;
using GaliosDen.Game.Art;
using UnityEngine;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// How genes reshape an heir. Every gene is one row in
    /// <see cref="BuildTable"/> (HeroGeneTable.cs) naming what it does on six
    /// axes: body and posture, hair and face, outfit, props, material and
    /// effects, idle motion. Combos have rows too. The rows of an heir are
    /// composed by the rules below before anything is built, so the skeleton,
    /// head, outfit and props all see the result.
    ///
    /// Composition rules:
    /// - Body: multipliers multiply, additions add, then everything is clamped,
    ///   so three genes never make a monster. Only Giant and Tiny scale the rig.
    /// - Posture: leans and tilts add and are clamped; the strongest gait wins.
    /// - Face: hair cut, brows, lids and mouth each take the strongest value
    ///   (latest in its enum); marks all show (each has its own spot); the
    ///   beard, hair streak and glowing tips of the highest-priority row win.
    /// - Outfit: the strongest palette and cape style win; every wear overlay
    ///   is built, each on its own part of the body. The family's crest colour
    ///   is never recoloured.
    /// - Props: one per slot. Primary props go highest priority first; one
    ///   that finds no free slot shrinks to a badge on the arm. Secondary props
    ///   that find no room are left off. A crown item replaces the knight's
    ///   plume; a hat-replacing item takes the place of a hat. Combo props
    ///   are placed before any gene's.
    /// - Effects: streams share two particle systems, at most four streams;
    ///   tints multiply; the strongest rim light wins.
    /// - Idle: amounts add and are clamped; up to three gestures take turns.
    /// - Moving parts (sway bones, floaters) are capped per hero; past the cap
    ///   a part is baked still, so a crowded heir keeps its draw calls.
    /// - Mirror-Handed reflects the finished body, so every slot swaps sides.
    /// - Giant and Tiny scale the rig at the end; props on a tiny body are
    ///   drawn larger, on a giant one smaller, so they read the same.
    /// </summary>
    public sealed partial class HeroModelFactory
    {
        /// <summary>Places on the body a prop can take. One prop per slot.</summary>
        private enum Slot
        {
            None,
            Crown,
            HeadSide,
            Above,
            Forehead,
            Eyes,
            Face,
            Ears,
            Neck,
            Chest,
            BeltLeft,
            BeltRight,
            BeltBack,
            Back,
            Cape,
            Shoulder,
            ShoulderPads,
            Arm,
            Hands,
            Wrist,
            OffHand,
            Thigh,
            Feet,
            Badge,
        }

        /// <summary>How the heir stands; the latest in the list wins.</summary>
        private enum Gait
        {
            None,
            Pigeon,
            Tiptoe,
            Planted,
            Float,
        }

        /// <summary>A hair cut drawn over the inherited style; the latest in the list wins.</summary>
        private enum HairCut
        {
            None,
            Neat,
            SideSwept,
            Cowlick,
            Bedhead,
            Messy,
            Upswept,
            Wild,
        }

        /// <summary>Brow shapes; the latest in the list wins.</summary>
        private enum Brows
        {
            Default,
            Soft,
            Calm,
            Bushy,
            Raised,
            Keen,
            Smug,
            Worried,
            Furrowed,
            Angry,
        }

        /// <summary>Eyelids and pupils; the latest in the list wins.</summary>
        private enum Lids
        {
            Open,
            Bright,
            Calm,
            Dreamy,
            Wince,
            Squint,
            Droopy,
            Wide,
        }

        /// <summary>Mouths; the latest in the list wins.</summary>
        private enum MouthShape
        {
            Default,
            Smile,
            Smirk,
            Pursed,
            Clenched,
            Wavy,
            Puffed,
            Chew,
            Open,
            Grin,
            Snarl,
        }

        /// <summary>Marks on the face and skin. All of them show; each has its own place.</summary>
        [Flags]
        private enum Marks
        {
            None = 0,
            Freckles = 1 << 0,
            Rosy = 1 << 1,
            RedNose = 1 << 2,
            EyeBags = 1 << 3,
            Scar = 1 << 4,
            WarPaint = 1 << 5,
            Sweat = 1 << 6,
            Wrinkles = 1 << 7,
            Cracks = 1 << 8,
            Soot = 1 << 9,
            Ink = 1 << 10,
            Bump = 1 << 11,
            Crumbs = 1 << 12,
            Jaw = 1 << 13,
            Sunburn = 1 << 14,
            Vein = 1 << 15,
            GoldTooth = 1 << 16,
            Paint = 1 << 17,
        }

        /// <summary>
        /// Palette shifts for the outfit. The latest in the list wins: the combo
        /// palettes come after every gene's, so a combo heir wears its colours.
        /// </summary>
        private enum Dye
        {
            None,
            Neat,
            Sunrise,
            Bright,
            Earthy,
            Faded,
            Pastel,
            Dark,
            Fiery,
            Charred,
            Pale,
            Icy,
            Cursed,
            Clash,

            // Combos.
            Stone,
            Sky,
            Gilded,
            Spirit,
            Fog,
            Blaze,
            Moon,
            Ruby,
            Ghost,
            Treasure,
            Rose,
            Ink,
        }

        /// <summary>What happens to capes, coat tails, pelts and hems; the latest in the list wins.</summary>
        private enum CapeStyle
        {
            Plain,
            Short,
            Trimmed,
            Coins,
            Patched,
            Tattered,
            Charred,
            Torn,
            Grand,
            Motley,
        }

        /// <summary>Particle streams a gene gives off.</summary>
        [Flags]
        private enum Fx
        {
            None = 0,
            Embers = 1 << 0,
            Sparkle = 1 << 1,
            Wisps = 1 << 2,
            Steam = 1 << 3,
            Dust = 1 << 4,
            Bubbles = 1 << 5,
            Sweat = 1 << 6,
            Petals = 1 << 7,
            Leaves = 1 << 8,
            Pebbles = 1 << 9,
            Notes = 1 << 10,
            Fog = 1 << 11,
            Glint = 1 << 12,
            Mist = 1 << 13,
            Hearts = 1 << 14,
            Coins = 1 << 15,
            Feathers = 1 << 16,
            Flames = 1 << 17,
            Smoke = 1 << 18,
            Drips = 1 << 19,
        }

        /// <summary>Where a builder puts its shapes: a pivot, an origin and a turn, so one builder fits any slot.</summary>
        private struct Mount
        {
            public Slot Slot;
            public Transform Parent;
            public Vector3 Origin;
            public Quaternion Turn;
            public float Scale;

            /// <summary>+1 on the weapon side, -1 on the off side.</summary>
            public int Side;
        }

        /// <summary>A prop given its place on the body.</summary>
        private struct Placement
        {
            public GeneLook Row;
            public Slot Slot;
            public Action<Frame, Mount> Build;
        }

        /// <summary>
        /// One gene (or combo) on every axis. A row in the table sets only
        /// what it changes; the same type holds the composed result, which is
        /// why every field has a neutral default.
        /// </summary>
        private sealed class GeneLook
        {
            public GeneId Gene;
            public bool IsCombo;
            public GeneComboId Combo;

            /// <summary>The primary prop's claim on a slot; also breaks ties on the other axes.</summary>
            public int Priority;

            // Props.
            public Slot Primary;
            public Slot Fallback;
            public Color Badge = Color.white;
            public Action<Frame, Mount> Build;
            public Slot Primary2;
            public Slot Fallback2;
            public Action<Frame, Mount> Build2;

            /// <summary>The primary prop is headgear that takes the place of a hat when it sits on the crown.</summary>
            public bool ReplacesHat;

            // Body.
            public float Scale = 1f;
            public float Height = 1f;
            public float Bulk = 1f;
            public float Shoulders = 1f;
            public float Arms = 1f;
            public float Reach = 1f;
            public float Legs = 1f;
            public float Stance = 1f;
            public float Head = 1f;
            public float Hands = 1f;
            public float Eyes = 1f;
            public float Belly;

            // Posture.
            public float Lean;
            public float HeadPitch;
            public float HeadRoll;
            public float HeadForward;
            public float Shrug;
            public float Hover;
            public float Splay;
            public float Hips;
            public float HatTilt;

            /// <summary>How far plumes and feathers flop over, 0 to 1.</summary>
            public float Droop;

            public Gait Gait;

            // Hair and face.
            public HairCut Cut;
            public Brows Brows;
            public Lids Lids;
            public MouthShape Mouth;
            public Marks Marks;
            public int Beard = -1;
            public Color? Streak;
            public Color? Tips;

            // Outfit.
            public Dye Dye;
            public CapeStyle Cape;
            public bool NoPauldrons;
            public Action<Frame> WearOverlay;

            // Material and effects.
            public Action<Frame> SkinOverlay;
            public Fx Fx;
            public Color Tint = Color.white;
            public float Rim = -1f;
            public Color? AuraColor;
            public Action<Frame> SignBuild;

            // Idle.
            public float BobSpeed = 1f;
            public float BobAmount = 1f;
            public float Breath = 1f;
            public float BreathDepth = 1f;
            public float LookAround = 1f;
            public float Shift = 1f;
            public HeroIdle Motion;

            // ---------- Row setters (the table reads as one line per axis) ----------

            public GeneLook Prop(Slot primary, Slot fallback, int priority, int badge, Action<Frame, Mount> build, bool replacesHat = false)
            {
                Primary = primary;
                Fallback = fallback;
                Priority = priority;
                Badge = Palette.Hex(badge);
                Build = build;
                ReplacesHat = replacesHat;
                return this;
            }

            public GeneLook Prop2(Slot primary, Slot fallback, Action<Frame, Mount> build)
            {
                Primary2 = primary;
                Fallback2 = fallback;
                Build2 = build;
                return this;
            }

            public GeneLook Body(float scale = 1f, float height = 1f, float bulk = 1f, float shoulders = 1f, float arms = 1f, float reach = 1f,
                float legs = 1f, float stance = 1f, float head = 1f, float hands = 1f, float eyes = 1f, float belly = 0f)
            {
                Scale = scale;
                Height = height;
                Bulk = bulk;
                Shoulders = shoulders;
                Arms = arms;
                Reach = reach;
                Legs = legs;
                Stance = stance;
                Head = head;
                Hands = hands;
                Eyes = eyes;
                Belly = belly;
                return this;
            }

            public GeneLook Posture(float lean = 0f, float headPitch = 0f, float headRoll = 0f, float headForward = 0f, float shrug = 0f,
                float hover = 0f, float splay = 0f, float hips = 0f, float hatTilt = 0f, Gait gait = Gait.None, float droop = 0f)
            {
                Droop = droop;
                Lean = lean;
                HeadPitch = headPitch;
                HeadRoll = headRoll;
                HeadForward = headForward;
                Shrug = shrug;
                Hover = hover;
                Splay = splay;
                Hips = hips;
                HatTilt = hatTilt;
                Gait = gait;
                return this;
            }

            public GeneLook Face(HairCut cut = HairCut.None, Brows brows = Brows.Default, Lids lids = Lids.Open, MouthShape mouth = MouthShape.Default,
                Marks marks = Marks.None, int beard = -1, int streak = -1, int tips = -1)
            {
                Cut = cut;
                Brows = brows;
                Lids = lids;
                Mouth = mouth;
                Marks = marks;
                Beard = beard;
                if (streak >= 0) Streak = Palette.Hex(streak);
                if (tips >= 0) Tips = Palette.Hex(tips);
                return this;
            }

            public GeneLook Outfit(Dye dye = Dye.None, Action<Frame> wear = null, CapeStyle cape = CapeStyle.Plain, bool noPauldrons = false)
            {
                Dye = dye;
                WearOverlay = wear;
                Cape = cape;
                NoPauldrons = noPauldrons;
                return this;
            }

            public GeneLook Material(Fx fx = Fx.None, Action<Frame> skin = null, int tint = -1, float rim = -1f)
            {
                Fx = fx;
                SkinOverlay = skin;
                if (tint >= 0) Tint = Palette.Hex(tint);
                Rim = rim;
                return this;
            }

            public GeneLook Idle(float bob = 1f, float bobAmount = 1f, float breath = 1f, float breathDepth = 1f, float look = 1f, float shift = 1f,
                float sway = 0f, float swayRate = 0f, float bounce = 0f, float tremor = 0f, float shiver = 0f, float dart = 0f, float nod = 0f,
                float beat = 0f, float huff = 0f, float tap = 0f, HeroGesture gesture = HeroGesture.None, HeroGesture gesture2 = HeroGesture.None)
            {
                BobSpeed = bob;
                BobAmount = bobAmount;
                Breath = breath;
                BreathDepth = breathDepth;
                LookAround = look;
                Shift = shift;
                Motion = new HeroIdle
                {
                    Sway = sway, SwayRate = swayRate, Bounce = bounce, Tremor = tremor, Shiver = shiver, Dart = dart, Nod = nod,
                    Beat = beat, Huff = huff, Tap = tap, Gesture1 = gesture, Gesture2 = gesture2,
                };
                return this;
            }

            /// <summary>A combo's signature: an aura behind the heir and something built that only this combo has.</summary>
            public GeneLook Signature(int aura, Action<Frame> build)
            {
                AuraColor = Palette.Hex(aura);
                SignBuild = build;
                return this;
            }

            // ---------- Composition ----------

            /// <summary>Folds another row into this composed look; rows arrive highest priority first.</summary>
            public void Absorb(GeneLook r)
            {
                Scale *= r.Scale;
                Height *= r.Height;
                Bulk *= r.Bulk;
                Shoulders *= r.Shoulders;
                Arms *= r.Arms;
                Reach *= r.Reach;
                Legs *= r.Legs;
                Stance *= r.Stance;
                Head *= r.Head;
                Hands *= r.Hands;
                Eyes *= r.Eyes;
                Belly += r.Belly;

                Lean += r.Lean;
                HeadPitch += r.HeadPitch;
                HeadRoll += r.HeadRoll;
                HeadForward += r.HeadForward;
                Shrug += r.Shrug;
                Hover = Mathf.Max(Hover, r.Hover);
                Splay += r.Splay;
                Hips += r.Hips;
                HatTilt += r.HatTilt;
                Droop = Mathf.Max(Droop, r.Droop);
                if (r.Gait > Gait) Gait = r.Gait;

                if (r.Cut > Cut) Cut = r.Cut;
                if (r.Brows > Brows) Brows = r.Brows;
                if (r.Lids > Lids) Lids = r.Lids;
                if (r.Mouth > Mouth) Mouth = r.Mouth;
                Marks |= r.Marks;
                if (Beard < 0) Beard = r.Beard;
                if (!Streak.HasValue) Streak = r.Streak;
                if (!Tips.HasValue) Tips = r.Tips;

                if (r.Dye > Dye) Dye = r.Dye;
                if (r.Cape > Cape) Cape = r.Cape;
                NoPauldrons |= r.NoPauldrons;

                Fx |= r.Fx;
                Tint *= r.Tint;
                Rim = Mathf.Max(Rim, r.Rim);
                if (!AuraColor.HasValue) AuraColor = r.AuraColor;

                BobSpeed *= r.BobSpeed;
                BobAmount *= r.BobAmount;
                Breath *= r.Breath;
                BreathDepth *= r.BreathDepth;
                LookAround *= r.LookAround;
                Shift *= r.Shift;
                Motion.Add(r.Motion);
            }

            /// <summary>Clamps the composed look so stacked genes stay a person.</summary>
            public void Settle()
            {
                Scale = Mathf.Clamp(Scale, TinyScale, GiantScale);
                Height = Mathf.Clamp(Height, 0.8f, 1.15f);
                Bulk = Mathf.Clamp(Bulk, 0.82f, 1.3f);
                Shoulders = Mathf.Clamp(Shoulders, 0.85f, 1.3f);
                Arms = Mathf.Clamp(Arms, 0.8f, 1.4f);
                Reach = Mathf.Clamp(Reach, 0.85f, 1.12f);
                Legs = Mathf.Clamp(Legs, 0.8f, 1.45f);
                Stance = Mathf.Clamp(Stance, 0.85f, 1.45f);
                Head = Mathf.Clamp(Head, 0.8f, 1.38f);
                Hands = Mathf.Clamp(Hands, 0.9f, 1.45f);
                Eyes = Mathf.Clamp(Eyes, 0.9f, 1.3f);
                Belly = Mathf.Clamp(Belly, 0f, 0.26f);

                Lean = Mathf.Clamp(Lean, -8f, 16f);
                HeadPitch = Mathf.Clamp(HeadPitch, -14f, 14f);
                HeadRoll = Mathf.Clamp(HeadRoll, -14f, 14f);
                HeadForward = Mathf.Clamp(HeadForward, 0f, 0.08f);
                Shrug = Mathf.Clamp(Shrug, 0f, 0.05f);
                Hover = Mathf.Clamp(Hover, 0f, 0.16f);
                Splay = Mathf.Clamp(Splay, -8f, 10f);
                Hips = Mathf.Clamp(Hips, -5f, 5f);
                HatTilt = Mathf.Clamp(HatTilt, -18f, 18f);

                BobSpeed = Mathf.Clamp(BobSpeed, 0.5f, 1.8f);
                BobAmount = Mathf.Clamp(BobAmount, 0.4f, 2.5f);
                Breath = Mathf.Clamp(Breath, 0.6f, 1.4f);
                BreathDepth = Mathf.Clamp(BreathDepth, 0.6f, 1.8f);
                LookAround = Mathf.Clamp(LookAround, 0.3f, 1.8f);
                Shift = Mathf.Clamp(Shift, 0.3f, 2.5f);
                Motion.Clamp();
            }
        }

        private static readonly GeneLook[] Table = BuildTable();
        private static readonly GeneLook[] ComboTable = BuildComboTable();

        /// <summary>Starts a gene's row.</summary>
        private static GeneLook Gene(GeneLook[] t, GeneId gene)
        {
            var row = new GeneLook { Gene = gene };
            t[(int)gene] = row;
            return row;
        }

        /// <summary>Starts a combo's row; combos claim their slots before any gene.</summary>
        private static GeneLook Combo(GeneLook[] t, GeneComboId combo)
        {
            var row = new GeneLook { IsCombo = true, Combo = combo, Priority = ComboPriority };
            t[(int)combo] = row;
            return row;
        }

        private const int ComboPriority = 100;

        /// <summary>The rows an heir wears, highest priority first, and their composition.</summary>
        private static GeneLook Compose(HeroSpec spec, List<GeneLook> rows)
        {
            rows.Clear();
            var genes = spec.Genes;
            for (int i = 0; i < genes.Count; i++)
            {
                int index = (int)genes[i];
                if (index < 0 || index >= Table.Length || Table[index] == null) continue;
                // Highest priority first; ties keep the heir's gene order.
                var row = Table[index];
                int at = rows.Count;
                while (at > 0 && rows[at - 1].Priority < row.Priority) at--;
                rows.Insert(at, row);
            }

            if (genes.Count >= 2)
            {
                var combos = GeneComboCatalog.CombosFor(genes);
                for (int i = 0; i < combos.Count; i++)
                {
                    var row = ComboTable[(int)combos[i]];
                    if (row != null) rows.Insert(0, row);
                }
            }

            var look = new GeneLook();
            for (int i = 0; i < rows.Count; i++) look.Absorb(rows[i]);
            look.Settle();
            return look;
        }

        /// <summary>The slots a class's own gear already fills.</summary>
        private static int ClassSlots(HeroClassId heroClass)
        {
            switch (heroClass)
            {
                case HeroClassId.Alchemist: return Bit(Slot.Forehead) | Bit(Slot.Back) | Bit(Slot.Cape);
                case HeroClassId.Bard: return Bit(Slot.Back) | Bit(Slot.Cape);
                default: return Bit(Slot.Cape);
            }
        }

        private static int Bit(Slot slot) => 1 << (int)slot;

        /// <summary>
        /// Decides where every prop goes before anything is built, so the
        /// skeleton and the outfit can make room (no plume under a nightcap,
        /// no hat under a sun hat, gloves on the hands).
        /// </summary>
        private static void PlaceGenes(Frame f)
        {
            int taken = ClassSlots(f.Spec.HeroClass);
            var rows = f.Rows;
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                if (row.Build == null) continue;
                Slot slot;
                if (row.Primary != Slot.None && (taken & Bit(row.Primary)) == 0) slot = row.Primary;
                else if (row.Fallback != Slot.None && (taken & Bit(row.Fallback)) == 0) slot = row.Fallback;
                else slot = Slot.Badge;
                if (slot != Slot.Badge) taken |= Bit(slot);
                f.Placed.Add(new Placement { Row = row, Slot = slot, Build = row.Build });
                if (slot == Slot.Crown)
                {
                    f.PlumeOff = true;
                    if (row.ReplacesHat) f.HatOff = true;
                }

                if (slot == Slot.Hands && !row.IsCombo)
                {
                    if (row.Gene == GeneId.SteadyHands) f.Gloved = true;
                    if (row.Gene == GeneId.Butterfingers) f.BandagedHands = true;
                }
            }

            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                if (row.Build2 == null) continue;
                Slot slot;
                if (row.Primary2 != Slot.None && (taken & Bit(row.Primary2)) == 0) slot = row.Primary2;
                else if (row.Fallback2 != Slot.None && (taken & Bit(row.Fallback2)) == 0) slot = row.Fallback2;
                else continue;
                taken |= Bit(slot);
                f.Placed.Add(new Placement { Row = row, Slot = slot, Build = row.Build2 });
            }

            f.Gear = GearFor(f.Spec.HeroClass, f.HatOff);
            if (f.Bust && f.Gear == Headgear.Helmet) f.Gear = Headgear.None;
            if (HasCombo(f, GeneComboId.SecondSight)) f.LampColor = Palette.Hex(0xC08CFF);

            // The mesh budget: about sixteen renderers for a crowded heir, counting the shadow and the unbaked extras.
            int extras = 1;
            if (f.Spec.Has(GeneId.Haunted)) extras += 2;
            if (f.Spec.Has(GeneId.EchoBlade)) extras += 2;
            if (f.T.AuraColor.HasValue || f.Spec.Has(GeneId.GhostTouched)) extras += 1;
            if (f.Spec.Has(GeneId.NightBlind)) extras += 1;
            if (f.Spec.HeroClass == HeroClassId.Alchemist) extras += 1;
            if (f.T.Fx != Fx.None) extras += 1;
            f.MaxGroups = Mathf.Max(10, 16 - extras);
        }

        private static bool HasCombo(Frame f, GeneComboId combo)
        {
            for (int i = 0; i < f.Rows.Count; i++)
            {
                if (f.Rows[i].IsCombo && f.Rows[i].Combo == combo) return true;
            }

            return false;
        }

        private static Headgear GearFor(HeroClassId heroClass, bool hatOff)
        {
            switch (heroClass)
            {
                case HeroClassId.Knight: return Headgear.Helmet;
                case HeroClassId.Duelist:
                case HeroClassId.Bard: return hatOff ? Headgear.None : Headgear.Hat;
                case HeroClassId.Brute: return Headgear.Topknot;
                default: return Headgear.None;
            }
        }

        /// <summary>Builds every placed prop, then the skin overlays, the combo signatures and the particle streams.</summary>
        private static void Genes(Frame f)
        {
            for (int i = 0; i < f.Placed.Count; i++)
            {
                var p = f.Placed[i];
                if (p.Slot == Slot.Badge) BadgePin(f, p.Row.Badge, f.Badges++);
                else p.Build(f, MountFor(f, p.Slot));
            }

            for (int i = 0; i < f.Rows.Count; i++)
            {
                var row = f.Rows[i];
                if (row.SkinOverlay != null) row.SkinOverlay(f);
                if (row.SignBuild != null) row.SignBuild(f);
            }

            DefaultStreams(f, f.T.Fx);
        }

        /// <summary>The outfit overlays of every row, built while the palette filter is on.</summary>
        private static void Wear(Frame f)
        {
            for (int i = 0; i < f.Rows.Count; i++)
            {
                var row = f.Rows[i];
                if (row.WearOverlay != null) row.WearOverlay(f);
            }
        }

        private static Mount MountFor(Frame f, Slot slot)
        {
            var m = BaseMount(f, slot);
            // Body props on a tiny heir are drawn larger and on a giant smaller, so they read the same; head props ride the head's own scale.
            if (m.Parent != f.Head) m.Scale *= f.PropScale;
            return m;
        }

        private static Mount BaseMount(Frame f, Slot slot)
        {
            switch (slot)
            {
                case Slot.Crown: return At(slot, f.Head, new Vector3(0, f.HeadTop - 0.03f, -0.03f), Vector3.zero, 1);
                case Slot.HeadSide: return At(slot, f.Head, f.FeatherAt, f.FeatherEuler, f.FeatherAt.x >= 0f ? 1 : -1, AccessoryScale);
                // Over the head and a little to the shield side: from the fight camera the enemy stands past the weapon shoulder.
                case Slot.Above: return At(slot, f.Head, new Vector3(-0.2f, f.HeadTop + 0.3f, -0.06f), Vector3.zero, 1, 1.15f);
                case Slot.Forehead: return At(slot, f.Head, new Vector3(0, f.Gear == Headgear.Helmet ? 0.31f : 0.27f, -0.01f), Vector3.zero, 1);
                case Slot.Eyes: return At(slot, f.Head, new Vector3(0, 0.135f, 0.27f), Vector3.zero, 1);
                case Slot.Face: return At(slot, f.Head, new Vector3(-0.15f, 0.04f, 0.205f), new Vector3(0, -32, 0), -1);
                case Slot.Ears: return At(slot, f.Head, new Vector3(0, 0.1f, -0.01f), Vector3.zero, 1);
                case Slot.Neck: return At(slot, f.Body, new Vector3(0, f.NeckY - 0.1f, 0), Vector3.zero, 1);
                case Slot.Chest:
                    return At(slot, f.Body, new Vector3(-f.TorsoW * 0.22f, f.ShoulderY - 0.12f, f.TorsoD * 0.5f + 0.04f + f.Belly * 0.4f), Vector3.zero, -1);
                case Slot.BeltLeft: return OnBelt(f, slot, -BeltSideAngle, -1);
                case Slot.BeltRight: return OnBelt(f, slot, BeltSideAngle, 1);
                case Slot.BeltBack: return At(slot, f.Body, new Vector3(0, f.BeltY - 0.03f, -(f.BeltRz + 0.03f)), new Vector3(0, 180, 0), 1, AccessoryScale);
                case Slot.Back:
                {
                    float cape = f.Spec.HeroClass == HeroClassId.Knight ? 0.09f : f.Spec.HeroClass == HeroClassId.Brute ? 0.06f : 0f;
                    return At(slot, f.Body, new Vector3(0, f.ShoulderY - 0.16f, -(f.TorsoD * 0.5f + 0.03f + cape)), new Vector3(0, 180, 0), 1);
                }

                case Slot.Shoulder:
                    return At(slot, f.Body, new Vector3(-f.ShoulderX * 0.95f, f.ShoulderY + ShoulderLift(f), -0.02f), Vector3.zero, -1, 1.2f);
                case Slot.ShoulderPads: return At(slot, f.WeaponArm, new Vector3(0, 0.05f, 0), Vector3.zero, 1);
                case Slot.Arm: return At(slot, f.WeaponArm, new Vector3(0, -f.ArmLen * 0.7f, 0), Vector3.zero, 1);
                case Slot.Hands: return At(slot, f.WeaponHand, Vector3.zero, Vector3.zero, 1);
                case Slot.Wrist: return At(slot, f.OffArm, new Vector3(0, -f.ArmLen * 2f + 0.05f, 0), Vector3.zero, -1);
                case Slot.OffHand: return At(slot, f.OffHand, Vector3.zero, Vector3.zero, -1);
                case Slot.Thigh:
                    return At(slot, f.Rig.rightLeg != null ? f.Rig.rightLeg : f.Body, new Vector3(f.LegT * 0.62f, -f.Hip * 0.3f, 0), new Vector3(0, 90, 0), 1);
                default: return At(slot, f.Head, Vector3.zero, Vector3.zero, 1);
            }
        }

        /// <summary>
        /// Small things on the belt and hat are drawn larger than life, so
        /// they still read from the fight camera.
        /// </summary>
        private const float AccessoryScale = 1.35f;

        /// <summary>Belt items hang toward the back of the hips (degrees from the front), where the fight camera sees them past the arms and shield.</summary>
        private const float BeltSideAngle = 102f;

        private static Mount OnBelt(Frame f, Slot slot, float angle, int side)
        {
            float a = angle * Mathf.Deg2Rad;
            var at = new Vector3(Mathf.Sin(a) * (f.BeltRx + 0.03f), f.BeltY - 0.02f, Mathf.Cos(a) * (f.BeltRz + 0.03f));
            return At(slot, f.Body, at, new Vector3(0, angle, 0), side, AccessoryScale * 1.1f);
        }

        /// <summary>How far above the shoulder joint the top of the shoulder is: pauldrons and fur stand taller.</summary>
        private static float ShoulderLift(Frame f)
        {
            switch (f.Spec.HeroClass)
            {
                case HeroClassId.Knight: return f.NoPauldrons ? 0.1f : 0.2f;
                case HeroClassId.Brute: return 0.2f;
                case HeroClassId.Bard: return 0.12f;
                default: return 0.09f;
            }
        }

        private static Mount At(Slot slot, Transform parent, Vector3 origin, Vector3 euler, int side, float scale = 1f) => new Mount
        {
            Slot = slot,
            Parent = parent,
            Origin = origin,
            Turn = Quaternion.Euler(euler),
            Scale = scale,
            Side = side,
        };

        /// <summary>The same mount on the other side of the body (arms, hands, ears, legs).</summary>
        private static Mount OtherSide(Frame f, Mount m)
        {
            var other = m;
            other.Side = -m.Side;
            if (m.Parent == f.WeaponArm) other.Parent = f.OffArm;
            else if (m.Parent == f.OffArm) other.Parent = f.WeaponArm;
            else if (m.Parent == f.WeaponHand) other.Parent = f.OffHand;
            else if (m.Parent == f.OffHand) other.Parent = f.WeaponHand;
            else other.Origin = new Vector3(-m.Origin.x, m.Origin.y, m.Origin.z);
            return other;
        }

        // ---------- Shapes relative to a mount ----------

        private static Vector3 MP(Mount m, Vector3 p) => m.Origin + m.Turn * (p * m.Scale);

        private static Vector3 ME(Mount m, Vector3 euler) => (m.Turn * Quaternion.Euler(euler)).eulerAngles;

        private static void MBall(Frame f, Mount m, Vector3 p, Vector3 size, Color c, Vector3 euler = default, float emission = 0f) =>
            f.Kit.Ball(m.Parent, MP(m, p), size * m.Scale, Glow(c, emission), ME(m, euler), emission);

        private static void MBox(Frame f, Mount m, Vector3 p, Vector3 size, Color c, Vector3 euler = default, float emission = 0f) =>
            f.Kit.Box(m.Parent, MP(m, p), size * m.Scale, Glow(c, emission), ME(m, euler), emission);

        private static void MPill(Frame f, Mount m, Vector3 p, Vector3 size, Color c, Vector3 euler = default, float emission = 0f) =>
            f.Kit.Pill(m.Parent, MP(m, p), size * m.Scale, Glow(c, emission), ME(m, euler), emission);

        private static void MCan(Frame f, Mount m, Vector3 p, Vector3 size, Color c, Vector3 euler = default, float emission = 0f) =>
            f.Kit.Can(m.Parent, MP(m, p), size * m.Scale, Glow(c, emission), ME(m, euler), emission);

        private static void MCone(Frame f, Mount m, Vector3 p, Vector3 size, Color c, Vector3 euler = default, float emission = 0f) =>
            f.Kit.Cone(m.Parent, MP(m, p), size * m.Scale, Glow(c, emission), ME(m, euler), emission);

        private static void MRing(Frame f, Mount m, Vector3 p, Vector3 size, Color c, Vector3 euler = default, float emission = 0f) =>
            f.Kit.Ring(m.Parent, MP(m, p), size * m.Scale, Glow(c, emission), ME(m, euler), emission);

        /// <summary>A child pivot at a mount point; shapes added to the returned mount move with it.</summary>
        private static Mount Hang(Frame f, Mount m, string name, Vector3 p, Vector3 euler = default)
        {
            var pivot = f.Kit.Pivot(m.Parent, name, MP(m, p), ME(m, euler));
            var child = m;
            child.Parent = pivot;
            child.Origin = Vector3.zero;
            child.Turn = Quaternion.identity;
            return child;
        }

        /// <summary>A mount on any pivot, for overlays that are not slotted.</summary>
        private static Mount On(Transform parent, Vector3 origin, Vector3 euler = default, float scale = 1f, int side = 1) =>
            At(Slot.None, parent, origin, euler, side, scale);

        /// <summary>Registers a floating part (star, cloud, sleepy Z): it bobs on its own and gets its own mesh while the budget allows.</summary>
        private static void Float(Frame f, Transform pivot)
        {
            f.Floaters.Add(pivot);
            if (f.Groups.Count < f.MaxGroups) f.Groups.Add(pivot);
        }

        // ---------- Badges ----------

        /// <summary>
        /// A small enamel patch on the outside of the weapon arm, below the
        /// shoulder: the look that found no room. The arm shows from behind
        /// and from the side whatever the class wears on its back.
        /// </summary>
        private static void BadgePin(Frame f, Color color, int index)
        {
            float lift = f.Spec.HeroClass == HeroClassId.Knight ? -0.24f : -0.14f;
            var at = new Vector3(f.ArmT * 0.52f + 0.012f, lift - index * 0.1f, -0.025f);
            var m = At(Slot.Badge, f.WeaponArm, at, new Vector3(0, 105, 0), 1, AccessoryScale);
            MCan(f, m, Vector3.zero, new Vector3(0.1f, 0.014f, 0.1f), color, new Vector3(90, 0, 0), 0.35f);
            MRing(f, m, new Vector3(0, 0, 0.004f), new Vector3(0.1f, 0.12f, 0.1f), Gold, new Vector3(90, 0, 0), 0.3f);
            MBall(f, m, new Vector3(0, 0, 0.012f), new Vector3(0.03f, 0.03f, 0.014f), Color.white, emission: 1.2f);
        }
    }
}
