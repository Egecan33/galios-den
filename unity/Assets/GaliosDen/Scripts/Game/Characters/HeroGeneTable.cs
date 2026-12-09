using System;
using GaliosDen.Core.Lineage;

namespace GaliosDen.Game.Characters
{
    /// <summary>
    /// What every gene and combo looks like, one row each. A row names its
    /// prop (and where it goes), then only the axes it changes: body,
    /// posture, face, outfit, material and effects, idle. Adding a gene is
    /// one row here plus, at most, one new builder.
    /// </summary>
    public sealed partial class HeroModelFactory
    {
        private static GeneLook[] BuildTable()
        {
            var t = new GeneLook[Enum.GetValues(typeof(GeneId)).Length];

            // ---------- Gifts ----------

            Gene(t, GeneId.EagleEye)
                .Prop(Slot.HeadSide, Slot.Shoulder, 5, 0xC98A3A, HawkFeathers)
                .Prop2(Slot.Wrist, Slot.None, FalconerGlove)
                .Body(eyes: 1.06f)
                .Posture(lean: -3f, headPitch: -5f)
                .Face(brows: Brows.Keen, lids: Lids.Bright)
                .Idle(look: 1.5f, dart: 0.35f, gesture: HeroGesture.Peer);

            Gene(t, GeneId.IronGut)
                .Prop(Slot.BeltRight, Slot.BeltLeft, 2, 0x5D6470, Tankard)
                .Prop2(Slot.Back, Slot.BeltBack, Keg)
                .Body(bulk: 1.06f, belly: 0.17f)
                .Face(mouth: MouthShape.Smile, marks: Marks.Rosy)
                .Outfit(wear: GutPlate)
                .Idle(breathDepth: 1.6f, breath: 0.85f, gesture: HeroGesture.PatBelly);

            Gene(t, GeneId.Lucky)
                .Prop(Slot.BeltRight, Slot.BeltLeft, 3, 0xD9A441, LuckyCharm)
                .Prop2(Slot.BeltBack, Slot.BeltLeft, Horseshoe)
                .Face(mouth: MouthShape.Smile, marks: Marks.Freckles)
                .Material(Fx.Sparkle)
                .Idle(bounce: 0.008f, gesture: HeroGesture.Hop);

            Gene(t, GeneId.Stonehide)
                .Prop(Slot.ShoulderPads, Slot.Back, 6, 0x8E8B9A, StoneCrags)
                .Body(bulk: 1.1f, shoulders: 1.06f, arms: 1.16f, legs: 1.08f)
                .Material(Fx.Pebbles, StoneSkin)
                .Idle(bob: 0.8f, breath: 0.8f, look: 0.6f, shift: 0.5f);

            Gene(t, GeneId.SilverTongue)
                .Prop(Slot.Neck, Slot.Chest, 4, 0xD9DEE8, Ruff)
                .Prop2(Slot.Ears, Slot.None, GoldEarring)
                .Posture(lean: -4f, headRoll: 4f, hatTilt: 10f)
                .Face(HairCut.Neat, Brows.Smug, mouth: MouthShape.Smirk)
                .Outfit(wear: SilverTrim, cape: CapeStyle.Trimmed)
                .Idle(gesture: HeroGesture.Flourish);

            Gene(t, GeneId.Haunted)
                .Prop(Slot.None, Slot.None, 0, 0xBFE6FF, null)
                .Posture(shrug: 0.02f)
                .Face(brows: Brows.Worried, lids: Lids.Wide, marks: Marks.EyeBags, streak: 0xF1EEE8)
                .Material(Fx.Wisps)
                .Idle(shiver: 0.35f, gesture: HeroGesture.GlanceBack);

            Gene(t, GeneId.Lightfoot)
                .Prop(Slot.Feet, Slot.None, 6, 0x9AD8FF, WingedBoots)
                .Body(height: 1.07f, bulk: 0.88f, arms: 0.9f, legs: 0.84f)
                .Posture(lean: -2f, gait: Gait.Tiptoe)
                .Outfit(cape: CapeStyle.Short)
                .Material(Fx.Feathers)
                .Idle(bob: 1.3f, bobAmount: 1.8f, bounce: 0.02f);

            Gene(t, GeneId.Bookworm)
                .Prop(Slot.BeltLeft, Slot.BeltBack, 3, 0x8E3424, Book)
                .Prop2(Slot.Back, Slot.BeltBack, ScrollCase)
                .Posture(lean: 5f, headPitch: 9f, headForward: 0.02f)
                .Face(brows: Brows.Raised, lids: Lids.Calm, marks: Marks.Ink)
                .Outfit(wear: ElbowPatches)
                .Idle(look: 0.6f, gesture: HeroGesture.LookDown);

            Gene(t, GeneId.PerfectPitch)
                .Prop(Slot.Back, Slot.BeltBack, 4, 0xFFD23F, TuningFork)
                .Prop2(Slot.Ears, Slot.None, BellEarrings)
                .Posture(headRoll: -3f)
                .Face(brows: Brows.Calm, lids: Lids.Calm, mouth: MouthShape.Smile)
                .Material(Fx.Notes)
                .Idle(beat: 0.8f, tap: 0.4f);

            Gene(t, GeneId.BeastFriend)
                .Prop(Slot.Shoulder, Slot.BeltRight, 9, 0x9A8A7A, Rat)
                .Face(brows: Brows.Soft, mouth: MouthShape.Smile, marks: Marks.Freckles)
                .Outfit(Dye.Earthy, FurCollar)
                .Idle(gesture: HeroGesture.LookAtPet);

            Gene(t, GeneId.EmberBlood)
                .Prop(Slot.None, Slot.None, 0, 0xFF8A2A, null)
                .Face(marks: Marks.Soot, tips: 0xFF8A2A)
                .Outfit(Dye.Charred, cape: CapeStyle.Charred)
                .Material(Fx.Embers, EmberVeins, rim: 0.35f);

            Gene(t, GeneId.Prodigy)
                .Prop(Slot.Above, Slot.Chest, 5, 0xFFD23F, Star)
                .Posture(lean: -2f, headPitch: -5f)
                .Face(brows: Brows.Raised, lids: Lids.Bright)
                .Outfit(Dye.Bright, PrizeSash)
                .Material(Fx.Sparkle)
                .Idle(gesture: HeroGesture.Hop);

            Gene(t, GeneId.EchoBlade)
                .Prop(Slot.Back, Slot.BeltBack, 5, 0x7FE8FF, SpectralBlade)
                .Outfit(wear: RuneTrim)
                .Material(Fx.Glint)
                .Idle(gesture: HeroGesture.Twirl);

            Gene(t, GeneId.SteadyHands)
                .Prop(Slot.Hands, Slot.None, 4, 0x7A5034, Gauntlets)
                .Posture(lean: -2f)
                .Face(HairCut.Neat, Brows.Calm, Lids.Calm)
                .Idle(breath: 0.85f, look: 0.45f, shift: 0.35f);

            Gene(t, GeneId.Stubborn)
                .Prop(Slot.Forehead, Slot.Arm, 4, 0xE2405A, Headband)
                .Body(shoulders: 1.06f)
                .Posture(lean: -2f, headPitch: 3f)
                .Face(brows: Brows.Furrowed, mouth: MouthShape.Clenched, marks: Marks.Jaw)
                .Idle(gesture: HeroGesture.HeadShake);

            // ---------- Burdens ----------

            Gene(t, GeneId.ToneDeaf)
                .Prop(Slot.Ears, Slot.None, 4, 0xF2D7E6, Earmuffs)
                .Posture(shrug: 0.02f, headRoll: 3f)
                .Face(brows: Brows.Worried, lids: Lids.Wince, mouth: MouthShape.Open)
                .Material(skin: SourNotes)
                .Idle(beat: 0.7f, gesture: HeroGesture.HeadShake);

            Gene(t, GeneId.NightBlind)
                .Prop(Slot.Crown, Slot.Forehead, 6, 0xFFC870, CandleLamp)
                .Prop2(Slot.BeltLeft, Slot.BeltRight, Lantern)
                .Posture(lean: 6f, headForward: 0.04f, headPitch: 3f)
                .Face(brows: Brows.Furrowed, lids: Lids.Squint)
                .Idle(look: 0.6f, gesture: HeroGesture.Peer);

            Gene(t, GeneId.Butterfingers)
                .Prop(Slot.Hands, Slot.None, 5, 0xEFE8D8, Mitts)
                .Prop2(Slot.BeltRight, Slot.BeltLeft, CrackedFlask)
                .Body(hands: 1.3f)
                .Face(brows: Brows.Worried, mouth: MouthShape.Wavy)
                .Outfit(wear: ForearmWraps)
                .Material(Fx.Drips)
                .Idle(gesture: HeroGesture.Fumble);

            Gene(t, GeneId.MirrorHanded)
                .Prop(Slot.BeltRight, Slot.BeltLeft, 2, 0xBFD8FF, HandMirror)
                .Posture(headRoll: 5f, hatTilt: -8f)
                .Face(HairCut.SideSwept)
                .Material(Fx.Glint)
                .Idle(gesture: HeroGesture.Twirl);

            Gene(t, GeneId.Colorblind)
                .Prop(Slot.Eyes, Slot.Chest, 3, 0xF06BA8, RoseMonocle)
                .Face(brows: Brows.Raised)
                .Outfit(Dye.Clash, cape: CapeStyle.Motley)
                .Idle(gesture: HeroGesture.LookDown);

            Gene(t, GeneId.Nearsighted)
                .Prop(Slot.Eyes, Slot.None, 5, 0x2A2329, Glasses)
                .Posture(lean: 6f, headForward: 0.05f, headPitch: 4f)
                .Face(brows: Brows.Raised, lids: Lids.Squint)
                .Idle(look: 0.7f, gesture: HeroGesture.Peer);

            Gene(t, GeneId.Optimist)
                .Prop(Slot.BeltBack, Slot.BeltLeft, 4, 0xFFC51F, Balloon)
                .Face(HairCut.Cowlick, Brows.Raised, Lids.Bright, MouthShape.Grin, Marks.Rosy)
                .Outfit(Dye.Bright, SunPin)
                .Idle(bounce: 0.014f, gesture: HeroGesture.Hop);

            Gene(t, GeneId.Squeamish)
                .Prop(Slot.OffHand, Slot.BeltRight, 3, 0xF4EFE0, Hanky)
                .Prop2(Slot.BeltBack, Slot.BeltLeft, FeatherDuster)
                .Posture(lean: -7f, shrug: 0.035f, headPitch: -3f)
                .Face(brows: Brows.Worried, lids: Lids.Wide, mouth: MouthShape.Wavy, marks: Marks.Sweat)
                .Material(Fx.Sweat)
                .Idle(shiver: 0.45f, gesture: HeroGesture.Flinch);

            Gene(t, GeneId.Clumsy)
                .Prop(Slot.Face, Slot.Forehead, 2, 0xF2D3A8, Plaster)
                .Posture(hips: 3f, headRoll: -4f, gait: Gait.Pigeon)
                .Face(brows: Brows.Worried, mouth: MouthShape.Wavy, marks: Marks.Bump)
                .Outfit(wear: KneePatches, cape: CapeStyle.Patched)
                .Idle(gesture: HeroGesture.Stumble);

            Gene(t, GeneId.Daydreamer)
                .Prop(Slot.Above, Slot.HeadSide, 4, 0xF2F0EA, Cloud)
                .Posture(headPitch: -9f, headRoll: 4f)
                .Face(brows: Brows.Soft, lids: Lids.Dreamy, mouth: MouthShape.Smile)
                .Idle(look: 1.6f, sway: 2f, swayRate: 0.22f, gesture: HeroGesture.Stretch);

            Gene(t, GeneId.Seasick)
                .Prop(Slot.BeltRight, Slot.BeltLeft, 3, 0x9CCB7A, Pail)
                .Prop2(Slot.Back, Slot.BeltBack, LifeRing)
                .Posture(lean: 4f, hips: -2f, headPitch: 4f)
                .Face(brows: Brows.Worried, lids: Lids.Droopy, mouth: MouthShape.Puffed, marks: Marks.Sweat)
                .Material(Fx.Bubbles)
                .Idle(sway: 4f, swayRate: 0.2f, gesture: HeroGesture.Hitch);

            Gene(t, GeneId.CursedBlood)
                .Prop(Slot.Wrist, Slot.BeltLeft, 5, 0x6B2F8F, Manacle)
                .Face(brows: Brows.Furrowed, marks: Marks.EyeBags)
                .Outfit(Dye.Cursed, cape: CapeStyle.Tattered)
                .Material(Fx.Mist, CursedVeins, 0xE6D8F2, 0.6f)
                .Idle(shiver: 0.2f);

            Gene(t, GeneId.ThinSkinned)
                .Prop(Slot.Crown, Slot.Neck, 5, 0xE8C878, SunHat, replacesHat: true)
                .Posture(shrug: 0.025f)
                .Face(brows: Brows.Worried, marks: Marks.Freckles | Marks.RedNose | Marks.Sunburn)
                .Outfit(wear: QuiltedSleeves)
                .Idle(gesture: HeroGesture.Flinch);

            Gene(t, GeneId.ShakyHands)
                .Prop(Slot.Arm, Slot.None, 3, 0xC9A66B, Lanyard)
                .Posture(shrug: 0.045f)
                .Face(brows: Brows.Worried, mouth: MouthShape.Wavy, marks: Marks.Sweat)
                .Material(Fx.Sweat)
                .Idle(tremor: 1f, shiver: 0.2f);

            Gene(t, GeneId.Restless)
                .Prop(Slot.BeltBack, Slot.BeltLeft, 3, 0xF2762E, Hourglass)
                .Posture(hips: 2f)
                .Face(HairCut.Messy, lids: Lids.Wide)
                .Outfit(wear: RolledSleeves)
                .Material(Fx.Dust)
                .Idle(look: 1.4f, shift: 2.2f, dart: 0.6f, tap: 1f, gesture: HeroGesture.Hop);

            // ---------- Quirks ----------

            Gene(t, GeneId.Giant)
                .Prop(Slot.None, Slot.None, 0, 0x8A93A6, null)
                .Body(GiantScale, bulk: 1.12f, shoulders: 1.1f, arms: 1.18f, legs: 1.15f, stance: 1.15f, head: 0.92f, hands: 1.1f)
                .Posture(lean: 4f, headForward: 0.02f, headPitch: 4f)
                .Outfit(wear: StretchedSeams, cape: CapeStyle.Short)
                .Idle(bob: 0.8f, breath: 0.85f, look: 0.7f, gesture: HeroGesture.LookDown);

            Gene(t, GeneId.Tiny)
                .Prop(Slot.None, Slot.None, 0, 0xF2B632, null)
                .Body(TinyScale, height: 0.94f, legs: 0.95f, head: 1.1f, eyes: 1.08f)
                .Posture(hatTilt: 12f)
                .Idle(bob: 1.25f, bounce: 0.012f, gesture: HeroGesture.Hop);

            Gene(t, GeneId.GlassCannon)
                .Prop(Slot.ShoulderPads, Slot.Back, 7, 0xBDEBFF, Crystals)
                .Body(bulk: 0.92f, arms: 0.88f, legs: 0.92f)
                .Face(marks: Marks.Cracks)
                .Outfit(wear: IcyRim)
                .Material(Fx.Glint, tint: 0xE4EEFF, rim: 0.9f);

            Gene(t, GeneId.OldSoul)
                .Prop(Slot.Face, Slot.BeltRight, 4, 0xC9C6C2, Pipe)
                .Prop2(Slot.BeltBack, Slot.BeltLeft, Cane)
                .Posture(lean: 11f, headPitch: -4f, headForward: 0.03f)
                .Face(brows: Brows.Bushy, lids: Lids.Calm, marks: Marks.Wrinkles, beard: 3)
                .Outfit(Dye.Faded)
                .Material(Fx.Smoke, SilverNape)
                .Idle(bob: 0.8f, breath: 0.75f, look: 0.6f, gesture: HeroGesture.Stretch);

            Gene(t, GeneId.Hothead)
                .Prop(Slot.None, Slot.None, 0, 0xE5482F, null)
                .Posture(lean: 5f, shrug: 0.02f)
                .Face(HairCut.Upswept, Brows.Angry, mouth: MouthShape.Snarl, marks: Marks.Vein)
                .Outfit(Dye.Fiery, RolledSleeves)
                .Material(Fx.Steam)
                .Idle(huff: 1f, gesture: HeroGesture.Stomp);

            Gene(t, GeneId.Sleepy)
                .Prop(Slot.Above, Slot.None, 5, 0x9AB8FF, Zzz)
                .Posture(lean: 4f, headPitch: 9f, headRoll: 12f, hips: -2f, droop: 1f)
                .Face(HairCut.Bedhead, lids: Lids.Droopy, marks: Marks.EyeBags)
                .Outfit(wear: PyjamaStripes)
                .Idle(bob: 0.7f, sway: 2.5f, swayRate: 0.2f, nod: 1f, gesture: HeroGesture.Yawn);

            Gene(t, GeneId.HeavyStep)
                .Prop(Slot.Feet, Slot.None, 6, 0x5D6470, IronBoots)
                .Body(legs: 1.15f, stance: 1.3f)
                .Posture(splay: 6f, gait: Gait.Planted)
                .Material(Fx.Dust)
                .Idle(bob: 0.8f, bobAmount: 0.6f, gesture: HeroGesture.Stomp);

            Gene(t, GeneId.Berserker)
                .Prop(Slot.None, Slot.None, 0, 0xC8303A, null)
                .Posture(lean: 7f, shrug: 0.02f)
                .Face(HairCut.Wild, Brows.Angry, mouth: MouthShape.Snarl, marks: Marks.WarPaint | Marks.Scar)
                .Outfit(wear: Bindings, cape: CapeStyle.Torn)
                .Idle(huff: 0.8f, gesture: HeroGesture.Stomp);

            Gene(t, GeneId.Glutton)
                .Prop(Slot.BeltRight, Slot.BeltLeft, 3, 0xA0522D, Drumstick)
                .Prop2(Slot.Back, Slot.BeltBack, FryingPan)
                .Body(bulk: 1.08f, belly: 0.22f)
                .Face(mouth: MouthShape.Chew, marks: Marks.Crumbs | Marks.Rosy)
                .Outfit(wear: Bib)
                .Idle(breathDepth: 1.3f, gesture: HeroGesture.PatBelly);

            Gene(t, GeneId.Teetotaler)
                .Prop(Slot.BeltLeft, Slot.BeltRight, 3, 0x3D7BF2, Canteen)
                .Posture(lean: -5f, headPitch: -4f)
                .Face(HairCut.Neat, Brows.Raised, mouth: MouthShape.Pursed)
                .Outfit(Dye.Neat, TemperanceRibbon)
                .Idle(shift: 0.6f, gesture: HeroGesture.Sip);

            Gene(t, GeneId.Hypochondriac)
                .Prop(Slot.Neck, Slot.Chest, 5, 0xE8B04A, Scarf)
                .Prop2(Slot.BeltRight, Slot.BeltLeft, PillPouch)
                .Body(bulk: 1.08f, arms: 1.1f)
                .Posture(shrug: 0.03f)
                .Face(brows: Brows.Worried, marks: Marks.RedNose | Marks.Sweat)
                .Idle(shiver: 0.3f, gesture: HeroGesture.Cough);

            Gene(t, GeneId.Magpie)
                .Prop(Slot.Neck, Slot.BeltRight, 3, 0xFFD23F, Trinkets)
                .Prop2(Slot.BeltRight, Slot.BeltLeft, KeyRing)
                .Face(lids: Lids.Bright, mouth: MouthShape.Grin, marks: Marks.GoldTooth)
                .Outfit(wear: Brooches, cape: CapeStyle.Coins)
                .Material(Fx.Glint)
                .Idle(dart: 0.5f, gesture: HeroGesture.LookDown);

            Gene(t, GeneId.Paranoid)
                .Prop(Slot.Thigh, Slot.BeltLeft, 4, 0x2A2329, ThighDaggers)
                .Body(shoulders: 0.86f)
                .Posture(lean: 6f, shrug: 0.03f, headForward: 0.02f)
                .Face(brows: Brows.Worried, lids: Lids.Wide)
                .Outfit(Dye.Dark, Cowl)
                .Idle(dart: 0.9f, gesture: HeroGesture.GlanceBack);

            Gene(t, GeneId.GhostTouched)
                .Prop(Slot.None, Slot.None, 0, 0xBFD8FF, null)
                .Posture(hover: 0.13f, gait: Gait.Float)
                .Face(brows: Brows.Soft, lids: Lids.Calm)
                .Outfit(Dye.Pale)
                .Material(Fx.Wisps, tint: 0xDCE6FF, rim: 1f)
                .Idle(bob: 0.7f, bobAmount: 2.2f);

            Gene(t, GeneId.Collector)
                .Prop(Slot.BeltBack, Slot.BeltRight, 4, 0x7A5232, Satchel)
                .Prop2(Slot.BeltLeft, Slot.BeltRight, Magnifier)
                .Face(brows: Brows.Raised, lids: Lids.Bright)
                .Outfit(wear: BadgeSash)
                .Idle(gesture: HeroGesture.LookDown);

            Gene(t, GeneId.LateBloomer)
                .Prop(Slot.Crown, Slot.HeadSide, 4, 0x58C24A, Sapling)
                .Body(height: 0.94f, head: 1.06f)
                .Face(brows: Brows.Soft, marks: Marks.Freckles)
                .Outfit(wear: Vine)
                .Material(Fx.Leaves)
                .Idle(gesture: HeroGesture.Stretch);

            Gene(t, GeneId.EarlyRiser)
                .Prop(Slot.Crown, Slot.HeadSide, 4, 0xF2762E, RoosterComb)
                .Prop2(Slot.BeltBack, Slot.BeltRight, AlarmClock)
                .Posture(lean: -4f, headPitch: -5f)
                .Face(brows: Brows.Raised, lids: Lids.Bright, mouth: MouthShape.Open)
                .Outfit(Dye.Sunrise)
                .Idle(bounce: 0.01f, gesture: HeroGesture.Crow);

            Gene(t, GeneId.Hoarder)
                .Prop(Slot.Back, Slot.BeltBack, 8, 0x8A5A36, Pack)
                .Prop2(Slot.BeltLeft, Slot.BeltRight, Pouches)
                .Posture(lean: 10f, headPitch: -6f)
                .Face(brows: Brows.Furrowed, lids: Lids.Wide)
                .Idle(bob: 0.8f, gesture: HeroGesture.Hitch);

            Gene(t, GeneId.Showboat)
                .Prop(Slot.ShoulderPads, Slot.Chest, 4, 0xFFD23F, Epaulettes)
                .Posture(lean: -4f, headPitch: -5f, hatTilt: -10f)
                .Face(brows: Brows.Smug, mouth: MouthShape.Grin)
                .Outfit(Dye.Bright, cape: CapeStyle.Grand)
                .Material(Fx.Sparkle)
                .Idle(gesture: HeroGesture.Flourish);

            Gene(t, GeneId.Gentle)
                .Prop(Slot.HeadSide, Slot.Chest, 3, 0xF06BA8, Flower)
                .Prop2(Slot.Above, Slot.Shoulder, Butterfly)
                .Posture(headRoll: 6f)
                .Face(brows: Brows.Soft, lids: Lids.Calm, mouth: MouthShape.Smile, marks: Marks.Rosy)
                .Outfit(Dye.Pastel)
                .Material(Fx.Petals)
                .Idle(sway: 1.5f, swayRate: 0.25f);

            // ---------- The later genes (props in HeroGeneLaterProps.cs) ----------

            Gene(t, GeneId.ThickSkull)
                .Prop(Slot.Crown, Slot.BeltBack, 5, 0x8A93A6, PotHelm, replacesHat: true)
                .Body(head: 1.06f)
                .Posture(headPitch: 3f)
                .Face(brows: Brows.Bushy, marks: Marks.Bump)
                .Idle(bob: 0.9f, gesture: HeroGesture.HeadShake);

            Gene(t, GeneId.Grudge)
                .Prop(Slot.None, Slot.None, 0, 0xC8303A, null)
                .Posture(lean: 4f, headPitch: 4f, shrug: 0.015f)
                .Face(brows: Brows.Furrowed, lids: Lids.Squint, mouth: MouthShape.Clenched, marks: Marks.WarPaint)
                .Idle(huff: 0.5f, gesture: HeroGesture.Stomp);

            Gene(t, GeneId.Hiccups)
                .Prop(Slot.Above, Slot.HeadSide, 3, 0xD8F4FF, HicBubble)
                .Face(brows: Brows.Raised, mouth: MouthShape.Puffed, marks: Marks.Rosy)
                .Idle(bounce: 0.012f, gesture: HeroGesture.Hitch);

            Gene(t, GeneId.StageFright)
                .Prop(Slot.None, Slot.None, 0, 0xCFE0FF, null)
                .Posture(headPitch: 5f, shrug: 0.03f)
                .Face(brows: Brows.Worried, lids: Lids.Wide, mouth: MouthShape.Wavy, marks: Marks.Sweat)
                .Outfit(Dye.Pale)
                .Material(Fx.Sweat, tint: 0xE6E9F2)
                .Idle(tremor: 0.5f, gesture: HeroGesture.Flinch);

            Gene(t, GeneId.Sleepwalker)
                .Prop(Slot.Crown, Slot.HeadSide, 5, 0x6F8FD8, Nightcap, replacesHat: true)
                .Posture(lean: 3f, headPitch: 8f, headRoll: 6f, droop: 1f)
                .Face(brows: Brows.Calm, lids: Lids.Droopy)
                .Idle(bob: 0.7f, sway: 3f, swayRate: 0.18f, nod: 0.6f, gesture: HeroGesture.Stumble);

            Gene(t, GeneId.Pacifist)
                .Prop(Slot.HeadSide, Slot.Chest, 3, 0xF2F0EA, WhiteFeather)
                .Posture(lean: -2f)
                .Face(brows: Brows.Soft, lids: Lids.Calm, mouth: MouthShape.Smile)
                .Idle(sway: 1.2f, swayRate: 0.22f);

            Gene(t, GeneId.NightOwl)
                .Prop(Slot.HeadSide, Slot.Crown, 3, 0x7A5636, OwlFeather)
                .Body(eyes: 1.2f)
                .Face(brows: Brows.Raised, lids: Lids.Wide, marks: Marks.EyeBags)
                .Outfit(Dye.Dark)
                .Idle(look: 1.4f, dart: 0.4f, gesture: HeroGesture.Peer);

            Gene(t, GeneId.Fanged)
                .Prop(Slot.Face, Slot.None, 4, 0xF1E9D2, Fangs)
                .Face(brows: Brows.Keen, mouth: MouthShape.Grin)
                .Outfit(Dye.Pale)
                .Material(tint: 0xE8E0EA);

            Gene(t, GeneId.Gambler)
                .Prop(Slot.BeltRight, Slot.BeltLeft, 3, 0xF1E9D2, BeltDice)
                .Face(brows: Brows.Smug, mouth: MouthShape.Smirk)
                .Idle(shift: 1.2f, gesture: HeroGesture.Fumble);

            Gene(t, GeneId.Loudmouth)
                .Prop(Slot.BeltLeft, Slot.BeltRight, 4, 0xD9A441, BeltHorn)
                .Posture(lean: -3f, headPitch: -4f)
                .Face(brows: Brows.Raised, mouth: MouthShape.Open)
                .Idle(huff: 0.4f, gesture: HeroGesture.Crow);

            Gene(t, GeneId.WordBlind)
                .Prop(Slot.BeltRight, Slot.BeltLeft, 3, 0x8E3424, UpsideDownBook)
                .Face(brows: Brows.Worried, lids: Lids.Squint)
                .Idle(gesture: HeroGesture.LookDown);

            Gene(t, GeneId.TopsyTurvy)
                .Prop(Slot.Crown, Slot.HeadSide, 3, 0xA98BFF, HairOnEnd, replacesHat: true)
                .Face(HairCut.Upswept, Brows.Raised, Lids.Wide)
                .Idle(bounce: 0.008f, gesture: HeroGesture.Stumble);

            return t;
        }

        /// <summary>
        /// The combos: each carries a palette, an aura and something only it
        /// has. Their props are placed before any gene's, so the signature
        /// always shows.
        /// </summary>
        private static GeneLook[] BuildComboTable()
        {
            var t = new GeneLook[Enum.GetValues(typeof(GeneComboId)).Length];

            Combo(t, GeneComboId.Mountain)
                .Prop(Slot.ShoulderPads, Slot.Back, ComboPriority, 0xF2F0EA, SnowPeaks)
                .Outfit(Dye.Stone)
                .Material(Fx.Dust)
                .Signature(0xB9C6D8, null);

            Combo(t, GeneComboId.Sparrow)
                .Prop(Slot.Above, Slot.Shoulder, ComboPriority, 0xC98A3A, Sparrow)
                .Prop2(Slot.Back, Slot.BeltBack, FeatherWings)
                .Outfit(Dye.Sky)
                .Material(Fx.Feathers)
                .Signature(0x9AD8FF, null);

            Combo(t, GeneComboId.Virtuoso)
                .Prop(Slot.Crown, Slot.Neck, ComboPriority, 0xFFD23F, Laurel)
                .Outfit(Dye.Gilded)
                .Material(Fx.Notes | Fx.Sparkle)
                .Signature(0xFFD86A, null);

            Combo(t, GeneComboId.SecondSight)
                .Prop(Slot.None, Slot.None, ComboPriority, 0xB15CFF, null)
                .Outfit(Dye.Spirit)
                .Material(Fx.Wisps)
                .Signature(0xB98CFF, ThirdEye);

            Combo(t, GeneComboId.LostInFog)
                .Prop(Slot.Above, Slot.HeadSide, ComboPriority, 0xC8D0DC, Question)
                .Outfit(Dye.Fog)
                .Material(Fx.Fog)
                .Signature(0xC8D0DC, null);

            Combo(t, GeneComboId.Wildfire)
                .Prop(Slot.Crown, Slot.None, ComboPriority, 0xFF6A1A, FlameCrown)
                .Outfit(Dye.Blaze, cape: CapeStyle.Charred)
                .Material(Fx.Embers | Fx.Flames)
                .Signature(0xFF7A2A, null);

            Combo(t, GeneComboId.Elder)
                .Prop(Slot.Above, Slot.None, ComboPriority, 0xFFF2B0, Moon)
                .Outfit(Dye.Moon, StarryShawl)
                .Signature(0x8EA4FF, null);

            Combo(t, GeneComboId.LastStand)
                .Prop(Slot.Back, Slot.BeltBack, ComboPriority, 0xE0243A, WarBanner)
                .Outfit(Dye.Ruby)
                .Material(Fx.Glint)
                .Signature(0xFF4A5A, RubyShards);

            Combo(t, GeneComboId.Medium)
                .Prop(Slot.Above, Slot.None, ComboPriority, 0x9FE8FF, SpiritCandles)
                .Outfit(Dye.Ghost)
                .Material(Fx.Wisps)
                .Signature(0x9FE8FF, null);

            Combo(t, GeneComboId.TreasureNose)
                .Prop(Slot.BeltRight, Slot.BeltLeft, ComboPriority, 0xFFD23F, GoldenRat)
                .Outfit(Dye.Treasure)
                .Material(Fx.Coins)
                .Signature(0xFFD23F, null);

            Combo(t, GeneComboId.Charmer)
                .Prop(Slot.Face, Slot.HeadSide, ComboPriority, 0xE0243A, RoseInTeeth)
                .Outfit(Dye.Rose)
                .Material(Fx.Hearts)
                .Signature(0xFF8AB8, null);

            Combo(t, GeneComboId.Scribe)
                .Prop(Slot.Back, Slot.HeadSide, ComboPriority, 0xF1E9D2, GiantQuill)
                .Prop2(Slot.Above, Slot.None, FloatingBook)
                .Outfit(Dye.Ink)
                .Signature(0xE8E0C8, null);

            Combo(t, GeneComboId.Dreamwalker)
                .Prop(Slot.BeltLeft, Slot.BeltRight, ComboPriority, 0xBFD0FF, NightLantern)
                .Outfit(Dye.Moon)
                .Material(Fx.Mist)
                .Signature(0x9AB8FF, null);

            Combo(t, GeneComboId.BloodFeud)
                .Prop(Slot.Arm, Slot.BeltLeft, ComboPriority, 0xC8303A, FeudBand)
                .Outfit(Dye.Ruby)
                .Material(Fx.Embers)
                .Signature(0xFF3B3B, null);

            Combo(t, GeneComboId.HighRoller)
                .Prop(Slot.Above, Slot.HeadSide, ComboPriority, 0xFFD23F, LuckyDie)
                .Outfit(Dye.Gilded)
                .Material(Fx.Coins)
                .Signature(0xFFD23F, null);

            Combo(t, GeneComboId.Saint)
                .Prop(Slot.Above, Slot.None, ComboPriority, 0xFFF2B0, SaintRing)
                .Outfit(Dye.Pale)
                .Material(Fx.Sparkle)
                .Signature(0xFFF2B0, null);

            return t;
        }
    }
}
