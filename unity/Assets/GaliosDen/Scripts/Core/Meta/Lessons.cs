using System;
using System.Collections.Generic;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Lineage;
using GaliosDen.Core.Minigames;
using GaliosDen.Core.Modes;
using GaliosDen.Core.Model;
using GaliosDen.Core.World;

namespace GaliosDen.Core.Meta
{
    /// <summary>What a lesson teaches: a rule of the duel, an enemy attack, an enemy trait or an event room.</summary>
    public enum LessonKind
    {
        Basics,
        Attack,
        Trait,
        Room,
        Mode,
        Gear,

        /// <summary>A boss with a lesson of its own (<see cref="Lesson.Boss"/>).</summary>
        Boss,

        /// <summary>The live side (the Today sheet).</summary>
        Live,

        /// <summary>The Pact of Damnation.</summary>
        Pact,

        /// <summary>The living family: who goes down, spouses, might, matches, the chronicle.</summary>
        Family,

        /// <summary>A choice card between fights.</summary>
        Event,

        /// <summary>A gene whose effect shows up in the fight by itself.</summary>
        Gene,

        /// <summary>A part of the game met outside a fight: classes, genes, heirlooms, the manor, curses, feats, biomes (<see cref="DiscoveryLesson"/>).</summary>
        Discovery,
    }

    /// <summary>
    /// The parts of the game a family meets between fights, each explained
    /// the first time it matters; their items (each class, gene, building,
    /// curse, feat and biome) have their own Codex pages.
    /// </summary>
    public enum DiscoveryLesson
    {
        /// <summary>An heir of another class than the founder's is chosen.</summary>
        Classes,

        /// <summary>An heir with genes is chosen.</summary>
        Genes,

        /// <summary>An heir with a gene combo is chosen.</summary>
        Combos,

        /// <summary>The family owns its first heirloom.</summary>
        Heirlooms,

        /// <summary>The Manor page is opened.</summary>
        Manor,

        /// <summary>The Den Curses page is opened once they are unlocked.</summary>
        Curses,

        /// <summary>The Feats page is opened.</summary>
        Feats,

        /// <summary>A gate leads into a new biome.</summary>
        Biomes,

        /// <summary>The Manor page is opened once the family has legacy points and knows the Manor.</summary>
        Legacy,

        /// <summary>The gate after the first boss that left its spoils.</summary>
        BossSpoils,

        /// <summary>The gate after Second Wind first turned a killing blow aside.</summary>
        SecondWind,
    }

    /// <summary>The live side of the game (the Today sheet), each explained the first time it is opened.</summary>
    public enum LiveLesson
    {
        /// <summary>The Today banner and its sheet.</summary>
        Today,

        /// <summary>The Hearth's daily gift and the streak.</summary>
        Hearth,

        /// <summary>Daily and weekly deeds.</summary>
        Deeds,

        /// <summary>House Rank, Renown and the rank track.</summary>
        Rank,

        /// <summary>The mutator of the day and the weekly theme.</summary>
        Mutator,

        /// <summary>Fair boards and open boards.</summary>
        Boards,

        /// <summary>Sigils and the wardrobe.</summary>
        Wardrobe,

        /// <summary>The house saved online and the key that brings it back.</summary>
        HouseKey,
    }

    /// <summary>The Pact of Damnation, explained as the family meets each part of it.</summary>
    public enum PactLesson
    {
        /// <summary>The pact opens: the Gatekeeper fell for the first time.</summary>
        Opened,

        /// <summary>The first descent under a sworn pact.</summary>
        Blight,

        /// <summary>The first bounty paid.</summary>
        Bounty,
    }

    /// <summary>The living family's rules, each explained the first time the family meets it.</summary>
    public enum FamilyLesson
    {
        /// <summary>The "who goes down?" picker opens: everyone of the blood and of age may go.</summary>
        WhoGoesDown,

        /// <summary>Someone who married in is selected: shown, never playable.</summary>
        MarriedIn,

        /// <summary>Someone with might is selected: veteran and blood might.</summary>
        Might,

        /// <summary>The match sheet opens: suitors, genes, renown and dowries.</summary>
        Matches,

        /// <summary>The chronicle opens after a run: what the years brought.</summary>
        Chronicle,

        /// <summary>The family tree first folds something away (a big house), or the picker first suggests: the views, stubs, FIND and the suggestions.</summary>
        TreeViews,

        /// <summary>The match sheet first shows a cousin of the house beside the outsiders: true blood against new blood.</summary>
        HouseMatch,

        /// <summary>The Training Yard or a card first offers a teacher and pupil pair.</summary>
        Training,

        /// <summary>A card first shows a mark a death or a lesson left.</summary>
        Marks,
    }

    /// <summary>The gear rules, each explained the first time the family meets it.</summary>
    public enum GearLesson
    {
        /// <summary>The first gear drop of a run.</summary>
        FirstDrop,

        /// <summary>The first time the family owns something it can wear.</summary>
        Equipping,

        /// <summary>The first visit to the shrine.</summary>
        Shrine,

        /// <summary>The first pack a boss unlocks.</summary>
        Packs,

        /// <summary>The first time worn gear is damaged or breaks.</summary>
        Durability,

        /// <summary>The first fall that leaves gear on a body.</summary>
        Body,

        /// <summary>The first shade laid to rest that gives gear back.</summary>
        Recovery,

        /// <summary>The first shiny item the family finds.</summary>
        Shiny,
    }

    /// <summary>The rules of the duel and the den that are not an attack pattern.</summary>
    public enum BasicLesson
    {
        YourTurn,
        Stagger,
        Focus,
        Potions,
        FloorGate,
        Boss,
        Elite,

        /// <summary>The Hall's card for a descent saved when the game was closed (unity/DESIGN.md, "Continuing a descent").</summary>
        Continue,

        // Each class active's tip, the first time an heir who has it enters a fight (LessonCatalog.For(AbilityId)).
        Bulwark,
        Riposte,
        Quake,
        Transmute,
        Lullaby,
    }

    /// <summary>
    /// One mechanic explained: the game stops, dims and shows it the first time the family meets it,
    /// and the Codex keeps every lesson to read again.
    /// </summary>
    public sealed class Lesson
    {
        internal Lesson(string id, LessonKind kind, string title, string verb, params string[] lines)
        {
            Id = id;
            Kind = kind;
            Title = title;
            Verb = verb;
            Lines = lines;
        }

        /// <summary>Stable save key, e.g. "attack:Strike", "basics:Stagger", "trait:Thorns", "room:Lockpick".</summary>
        public string Id { get; }

        public LessonKind Kind { get; }

        public string Title { get; }

        /// <summary>The word on the verb pill (TAP, HOLD ...) or the rule's name (STAGGER, FOCUS ...).</summary>
        public string Verb { get; }

        /// <summary>Two or three short lines: what you see, what to do, what it gets you.</summary>
        public IReadOnlyList<string> Lines { get; }

        /// <summary>The boss a <see cref="LessonKind.Boss"/> lesson is about, whose picture the game draws beside it; null for every other lesson.</summary>
        public BossId? Boss { get; internal set; }

        /// <summary>
        /// The picture drawn on the card and beside the Codex entry instead of
        /// a gesture (one of the <c>LessonCatalog.*Picture</c> keys); null for a
        /// lesson that shows its gesture.
        /// </summary>
        public string Picture { get; internal set; }
    }

    /// <summary>Every lesson in the game, in the order the Codex shows them.</summary>
    public static class LessonCatalog
    {
        private static readonly Dictionary<string, Lesson> ById = new Dictionary<string, Lesson>();
        private static readonly List<Lesson> Ordered = new List<Lesson>();
        private static readonly List<Lesson> Hidden = new List<Lesson>();

        static LessonCatalog()
        {
            // The rules of the duel.
            Add(Basic(BasicLesson.YourTurn, "Your Turn", "SLASH",
                "When the enemy's attacks end, it is your turn to strike.",
                "Arrows slide to the strike line: swipe each one's way as it crosses.",
                "A PERFECT beat deals double damage."));
            Add(Basic(BasicLesson.Stagger, "Stagger and Finisher", "STAGGER",
                "Parry every attack of a combo and the enemy staggers (a dodge does not count).",
                "Three arrows appear: swipe them in order.",
                "That is the finisher, your biggest hit."));
            Add(Basic(BasicLesson.Focus, "Focus and Ability", "FOCUS",
                "PERFECT parries fill the Focus bar under your health.",
                "When it is full, the ability button at the right lights up.",
                "Press it on your turn to use your class ability."));
            Add(Basic(BasicLesson.Potions, "Potions", "DRINK",
                "Tap the red flask at the bottom left to heal.",
                "The purple rage flask at the right gives rage: your next slashes hit harder.",
                "Potions are your real health in the den. Drink before it is too late."));
            Add(Basic(BasicLesson.FloorGate, "Descend or Escape", "GATE",
                "Every cleared floor ends at a gate.",
                "Descend for more gold and harder foes, or escape to bank what you carry.",
                "Fall in the den and the gold you carry is lost."));
            Add(Basic(BasicLesson.Boss, "Bosses", "BOSS",
                "A boss guards the end of the floor and fights in phases.",
                "At two thirds and one third of its health it changes and gains a new move.",
                "The banner names the new move: watch for it."));
            Add(Basic(BasicLesson.Elite, "Elites", "ELITE",
                "A gold outline marks an elite: one extra trait and half again the health.",
                "It adds one more attack to every combo.",
                "Beat it for triple gold and a sure potion."));
            Add(new Lesson(BasicId(BasicLesson.Continue), LessonKind.Basics, "Continuing a Descent", "CONTINUE",
                "Close the game in the den and your place is kept.",
                "Continue from the last room you cleared. A fight cut short starts again.",
                "Abandon ends the descent: nothing found below is kept.") { Picture = ResumePicture });

            // The class actives: what the button does, when it works, what it costs. Short, read as a tip.
            Add(Basic(BasicLesson.Bulwark, "Bulwark", "BULWARK",
                "Raise your shield: the next 2 challenges you fail deal half damage.",
                "Costs a full Focus bar, on your turn. Once per fight."));
            Add(Basic(BasicLesson.Riposte, "Riposte", "RIPOSTE",
                "Your next slash chain, or your next counter, deals 4x damage.",
                "Costs a full Focus bar, on your turn. PERFECT parries refill it."));
            Add(Basic(BasicLesson.Quake, "Quake", "QUAKE",
                "Hit the enemy for 40% of its max health at once (20% on a boss).",
                "Costs a full Focus bar, on your turn. PERFECT parries refill it."));
            Add(Basic(BasicLesson.Transmute, "Transmute", "TRANSMUTE",
                "Brew one health potion and one rage potion on the spot.",
                "Costs a full Focus bar, on your turn. PERFECT parries refill it."));
            Add(Basic(BasicLesson.Lullaby, "Lullaby", "LULLABY",
                "The enemy's attacks play at 70% speed until the fight ends.",
                "Costs a full Focus bar, on your turn. PERFECT parries refill it."));

            // The ways to play, explained the first time each is chosen.
            Add(Mode(GameModeId.Bloodline, "DESCEND",
                "The full game: your heir goes down floor by floor, through biomes, event rooms and bosses.",
                "Escape at a gate to bank the gold you carry. Fall and it is lost, and a child carries the name on.",
                "Gold builds the manor, bosses leave heirlooms, and every child inherits genes."));
            Add(Mode(GameModeId.DailyDen, "DAILY",
                "One den and one heir a day, the same for every player. Your manor stays home.",
                "Your score is the gold you bank by escaping; the best run of the day is kept.",
                "Nine rival houses run the same den. Tap BOARD to see where you stand."));
            Add(Mode(GameModeId.BossRush, "RUSH",
                "The four bosses back to back with your heir, one potion between them. There is no escape.",
                $"Each boss beaten is worth {ModeCatalog.BossRushPointsPerBoss} points, and the gold you carry counts too.",
                $"Beat all four in under {ModeCatalog.BossRushParSeconds / 60} minutes for a bonus on every second left."));
            Add(Mode(GameModeId.Gauntlet, "ENDURE",
                "One endless floor with enemies from every biome, and no way out.",
                "It gets harder every 5 kills, and a potion arrives every 10.",
                "Your score is your kills. Fight until you fall."));
            Add(Mode(GameModeId.Classic, "CLASSIC",
                "The original rules: only Strike and Heavy attacks, no classes, genes or event rooms.",
                "Gatekeeper Gabalio guards every third floor.",
                "Your manor and heirlooms still help, and escaping banks your gold."));
            Add(Mode(GameModeId.TrainingYard, "PRACTISE",
                "Practise any attack or room you have met, on a training dummy.",
                "Nothing is lost here: no damage, no cost, and feedback after every try.",
                "Learn a timing here before it costs an heir."));
            // Gear.
            Add(Gear(GearLesson.FirstDrop, "Loot", "LOOT",
                "The first foe you kill each descent drops gear. After that commons sometimes, elites often, bosses always.",
                "Your first find goes home whatever happens.",
                "The rest you carry like gold: escape to keep it, or it stays on your body."));
            Add(Gear(GearLesson.Equipping, "Wearing Gear", "WEAR",
                "Each slot holds one item: weapon, armor, charm, helm, boots and ring.",
                "Pick one in the gear screen to wear it. Rarer items add more stats.",
                "The whole family shares the same gear."));
            Add(Gear(GearLesson.Shrine, "The Shrine", "PULL",
                "Pay gold for a pull at the shrine to win a piece of gear.",
                "A ten-pull is cheaper and holds a Rare or better.",
                "A copy you already own turns into shards that level your gear."));
            Add(Gear(GearLesson.Packs, "Packs", "OPEN",
                "Beat a boss to unlock its pack at the shrine.",
                "A pack costs gold and always holds an item of a set rarity or better.",
                "Its odds are listed on the card."));
            Add(Gear(GearLesson.Durability, "Wear and Repair", "REPAIR",
                "Gear wears out: weapons with each fight, armor when you are hit, the rest with each floor.",
                "A broken item gives nothing until you repair it with gold.",
                "Better and higher-level gear lasts longer and costs more to mend."));
            Add(Gear(GearLesson.Body, "Left on the Body", "BODY",
                "When you fall, the loot you carried (all but your first find) and some of what you wore stay on your body.",
                "Your only item in a slot is never lost.",
                "Another heir may find the body again."));
            Add(Gear(GearLesson.Recovery, "Finding the Body", "RECOVER",
                "Laying a fallen relative's shade to rest finds their body.",
                "The best item always comes back, the others only sometimes. The rest is gone for good.",
                "What you recover is carried: escape to keep it."));
            Add(Gear(GearLesson.Shiny, "Shiny Gear", "GLEAM",
                "Now and then an item comes shiny. Any item, from any source, can.",
                "A shiny item's stats are 15% higher, it wears more slowly and it sells for five times as much.",
                "A Shiny Legendary is the rarest find in the den."));

            // The live side: the Today sheet.
            Add(Live(LiveLesson.Today, "Today in Gabalio's Den", "TODAY",
                "The banner at the top of this page opens Today: the gift, the deeds and the boards.",
                "Everything there is free, and nothing you earn there is ever taken back.",
                "Play for fun; the den keeps count."));
            Add(Live(LiveLesson.Hearth, "The Hearth", "GIFT",
                "Light the Hearth once a day for a small gift. 28 gifts make a round.",
                "Come back the next day to grow your streak. One missed day a week is forgiven.",
                "Every 7th day of a streak adds Sigils."));
            Add(Live(LiveLesson.Deeds, "Deeds", "DEED",
                "Three deeds a day and three a week, drawn the same for everyone.",
                "Play real runs to fill them, then tap CLAIM. The Training Yard does not count.",
                "Swap one deed a day for free if it does not suit you."));
            Add(Live(LiveLesson.Rank, "House Rank", "RANK",
                "Runs and deeds earn Renown. Renown raises your House Rank, up to 50.",
                "Each rank pays a reward: Sigils, shards, packs, crests and titles.",
                "A few ranks add a small perk, in open modes only."));
            Add(Live(LiveLesson.Mutator, "Rule of the Day", "TWIST",
                "Every day the Daily Den gets one twist, like double gold or tougher foes.",
                "Each week also has a theme: a featured class or boss that scores more.",
                "Both follow the date, so everyone plays the same day."));
            Add(Live(LiveLesson.Boards, "Fair and Open Boards", "BOARDS",
                "FAIR boards use the same heir and the same den for everyone: only skill counts.",
                "OPEN boards take your real Bloodline runs, with your manor and gear.",
                "Online, your house name and score join other players'. Rival houses fill in. Settings can turn it off."));
            Add(Live(LiveLesson.Wardrobe, "Sigils and the Wardrobe", "WEAR",
                "Sigils are earned in play, never bought. Spend them on crests, cloaks and trails.",
                "Tap an item to see it on your heir before you buy it.",
                "Looks only: nothing here makes a run easier."));
            Add(Live(LiveLesson.HouseKey, "The House Key", "KEY",
                "While Online is on, your house is also saved online, under a key of its own.",
                "Settings > Save backup shows the key. Write it down: it brings this house back on any device.",
                "Whoever has the key has the house, so keep it to yourself."));

            // The Pact of Damnation.
            Add(Pact(PactLesson.Opened, "The Pact of Damnation", "SWEAR",
                "The Bone Colossus has fallen: the Pact of Damnation is open, just above the DESCEND button.",
                "Swear conditions that make the den crueler. Each rank adds to the run's Blight.",
                "Higher Blight pays more gold, rarer loot and one-time boss bounties. Each boss you fell unlocks new conditions."));
            Add(Pact(PactLesson.Blight, "Blight", "BLIGHT",
                "This heir descends under the pact. The sigil at the top shows the Blight: tap it to read what you swore.",
                "Every boss felled at a new Blight threshold pays a bounty, once.",
                "Swear beyond your skill and the den keeps what you carry: a fall sends home only a share."));
            Add(Pact(PactLesson.Bounty, "Bounties", "BOUNTY",
                "A boss felled at a new Blight threshold paid its bounty: gold and shards, straight to the family.",
                "Every boss has a bounty at every threshold: Blight 2, 4, 6 and on.",
                "Raise the Blight and every boss's prize is new again."));

            // The enemies' attacks.
            Add(Attack(PatternId.Strike, "A gold ring closes around the enemy's blow.",
                "Tap the moment it closes to parry. A swipe dodges instead.",
                "In the bright band it is PERFECT, near it GOOD. A miss lands the hit."));
            Add(Attack(PatternId.Heavy, "A red ring means a blow too heavy to block.",
                "Swipe out of the way as the ring closes.",
                "A tap does not stop it."));
            Add(Attack(PatternId.Feint, "The first ring breaks before it closes: it is a fake.",
                "Keep your finger off it, then answer the quick ring that follows.",
                "Touching the fake counts as a miss."));
            Add(Attack(PatternId.Shadow, "The ring fades out halfway.",
                "Three sharp teks, then a deep dum: tap on the dum. Trust the sound, not your eyes.",
                "Sound off? The beats show as ripples (or turn on Visual sound cues in Settings)."));
            Add(Attack(PatternId.Twin, "Two rings come one after the other.",
                "Answer each one as it closes: tap, then tap again.",
                "Miss either and that blow lands."));
            Add(Attack(PatternId.Charge, "The enemy winds up a long blow.",
                "Hold your finger down: a gold bar fills.",
                "Let go when the bar reaches the line. This one cannot be dodged."));
            Add(Attack(PatternId.Sweep, "An arrow shows the way the blow sweeps.",
                "Swipe the way it points just as the blow lands.",
                "This one cannot be parried."));
            Add(Attack(PatternId.Flurry, "A burst of quick jabs.",
                "Tap as fast as you can to fill your guard.",
                "Fill it before the jabs stop."));
            Add(Attack(PatternId.Grapple, "The enemy grabs you.",
                "Tap the left side, then the right side, again and again.",
                "Break free before it squeezes."));
            Add(Attack(PatternId.Sigil, "A rune of numbered dots lights up.",
                "Draw through the dots in order without lifting your finger.",
                "Lift too soon and the spell lands."));
            Add(Attack(PatternId.Chant, "The drum plays a short rhythm.",
                "Listen for the deep dum and the sharp teks, or watch each drum flare; then tap the rhythm back.",
                "Every beat out of time lets damage through."));
            Add(Attack(PatternId.Volley, "Lanes glow where the bolts will land.",
                "Drag your hero out of the glowing lanes before they fall.",
                "Bolts cannot be parried, only dodged."));
            Add(Attack(PatternId.Bomb, "A bomb comes your way.",
                "Press on the bomb and swipe up to throw it back.",
                "Thrown back, it hits the enemy. It cannot be dodged."));
            Add(Attack(PatternId.WeakSpot, "On your turn a spot on the enemy glows.",
                "Tap the glowing spot before it closes.",
                "A hit there is worth more than a slash."));

            // The enemies' traits (shown by every enemy that has one, elites included).
            Add(Trait(EliteTrait.Armor, "Armored", "ARMOR",
                "GOOD hits glance off its armor and do little.",
                "Land PERFECT beats on your turn to hurt it."));
            Add(Trait(EliteTrait.Evasion, "Evasive", "EVADE",
                "It dodges some of your GOOD hits.",
                "PERFECT beats are the sure way through."));
            Add(Trait(EliteTrait.Thorns, "Thorns", "THORNS",
                "Its spikes prick you back when your hit is only GOOD.",
                "Aim every beat for PERFECT."));
            Add(Trait(EliteTrait.Regeneration, "Regeneration", "REGEN",
                "It heals a little at the start of each of its turns.",
                "Keep the pressure on and finish it fast."));
            Add(Trait(EliteTrait.LifeDrain, "Life Drain", "DRAIN",
                "It drinks the health it takes from you.",
                "Every parry and dodge starves it."));
            Add(Trait(EliteTrait.Warded, "Warded", "WARD",
                "A ward eats the first slash of each of your turns.",
                "Finishers and your ability go around it: parry the whole combo."));
            Add(Trait(EliteTrait.Frenzied, "Frenzied", "FRENZY",
                "Under half health it hits much harder.",
                "Save your Focus and rage for the second half and end it fast."));
            Add(Trait(EliteTrait.Thieving, "Thieving", "THIEF",
                "Every blow it lands takes some of the gold you carry.",
                "Kill it and the gold comes back. Walk past it and it is gone."));
            Add(Trait(EliteTrait.Deathless, "Deathless", "RISES",
                "The first time it falls, it gets up with a third of its health.",
                "Keep a potion and some Focus for the second fall."));

            // The event rooms (the HUD adds this floor's numbers when the room opens).
            foreach (var info in MinigameCatalog.All)
                Add(new Lesson(RoomId(info.Id), LessonKind.Room, info.RoomName, info.Verb, info.RuleLine, info.RewardText));

            // The living family, taught on the screens where each rule first shows.
            Add(Family(FamilyLesson.WhoGoesDown, "The Living Family", "CHOOSE", FamilyTreePicture,
                "Years pass with every descent: the family ages, weds, has children and dies of old age.",
                "Anyone of the blood who is 16 or older may go down, the heir who came home too.",
                "POWER says how deep someone is likely to go today, POTENTIAL how far they can still grow. Who stays home lives on."));
            Add(Family(FamilyLesson.MarriedIn, "Married In", "STAYS HOME", MarriedInPicture,
                "Spouses come from other houses and bring their genes to the children.",
                "They are never of the blood, so they can never go down into Gabalio's Den."));
            Add(Family(FamilyLesson.Might, "Might", "GROWS", MightPicture,
                "Each season in the den makes a veteran stronger: +1% max HP and damage, up to +4%. Great age takes it back.",
                "Children of proven parents are born with blood might, up to +5%. Together at most +8%."));
            Add(Family(FamilyLesson.Matches, "Matches", "WED", MatchPicture,
                "An unwed adult of the blood may wed one of three suitors from other houses.",
                "Each brings genes the children may inherit, renown and a dowry the house pays in gold.",
                "Left unwed, adults sometimes find someone on their own as the years pass."));
            Add(Family(FamilyLesson.Chronicle, "Meanwhile at the Manor", "READ", ChroniclePicture,
                "After each descent the chronicle tells what the years brought: weddings, births, deaths, children coming of age.",
                "If no one of the blood is of age, a cousin of a cadet branch answers the summons."));
            Add(Family(FamilyLesson.TreeViews, "A Big Family", "FOLD", TreeViewsPicture,
                "LIVING shows the living and the line to the heir. A folded branch shows how many it holds: tap it to open it.",
                "LINE shows only the heir's line, ALL the whole house. FIND lists everyone alive.",
                "With many of age, the picker suggests three and lists the rest under ALL."));
            Add(Family(FamilyLesson.HouseMatch, "Kin or Outsider", "CHOOSE", HouseMatchPicture,
                "A cousin of the house carries the family's own genes: more children breed true, and gain their blood might.",
                "But hidden flaws double up too, and nothing new comes in. An outsider brings new genes instead."));
            Add(Family(FamilyLesson.Training, "Lessons", "TEACH", TrainingPicture,
                "Anyone of the blood who has been down may teach one younger member who never has.",
                "After 2 descents the pupil keeps a little of the teacher's might and the teacher's technique.",
                "The Training Yard keeps one pair per level. A teacher who dies early leaves the lessons unfinished."));
            Add(Family(FamilyLesson.Marks, "Family Marks", "REMEMBER", MarksPicture,
                "A parent or teacher who falls while a child is young leaves a score to settle: more damage against that foe.",
                "A child who loses both parents young is raised by the house. Each mark's effect is written on the card."));

            // The secret boss, taught when he is first met and listed nowhere before that.
            AddSecret(BossId.UltimateGalio, "WRATH",
                "The First Keeper fell, and Gabalio woke again with red eyes.",
                "He is armored and slams sooner, and he changes three times, gaining moves each time.",
                "He wakes once in a run. Beat him, and the last gate stands open.");
            // What the family meets between fights.
            Add(Discovery(DiscoveryLesson.Classes, "Classes", "CLASS",
                "Every heir is born to a class: Knight, Duelist, Brute, Alchemist or Bard.",
                "Each class has its own health, timing windows and one ability, used with a full Focus bar.",
                "Build the Barracks to open more. A cousin of the new class comes home at once, ready to go down."));
            Add(Discovery(DiscoveryLesson.Genes, "Genes", "BLOOD",
                "Heirs inherit genes from both parents. Gifts help, Burdens hinder and pay more gold, Quirks do both.",
                "The child's card lists them; each shows on the heir too.",
                "Every gene has its page in the Codex once some heir shows it."));
            Add(Discovery(DiscoveryLesson.Combos, "Gene Combos", "COMBO",
                "Two genes in one heir can make something new: a combo.",
                "Its bonus comes on top of both genes.",
                "There are 16. The Codex keeps the ones your family has seen."));
            Add(Discovery(DiscoveryLesson.Heirlooms, "Heirlooms", "KEEP",
                "A boss leaves an heirloom the first time it falls.",
                "Heirlooms stay with the house forever and help every heir after.",
                "Five bosses, five heirlooms."));
            Add(Discovery(DiscoveryLesson.Manor, "The Manor", "BUILD",
                "Banked gold builds the manor, one building at a time.",
                "Each building helps every heir: more classes, health, potions, gold kept after a fall.",
                "Tap a building to see what its next level does."));
            Add(Discovery(DiscoveryLesson.Curses, "Den Curses", "CURSE",
                "Curses make the den harder on purpose: swifter foes, thicker hides, fewer potions.",
                "Turn them on before a descent. Each one adds to the gold the den pays.",
                "Turn them off whenever you like."));
            Add(Discovery(DiscoveryLesson.Feats, "Feats", "FEAT",
                "Feats are the den's great deeds: bosses felled, deep floors, long PERFECT streaks.",
                "Each pays gold once, the first time it is met.",
                "The list shows how far you are on each."));
            Add(Discovery(DiscoveryLesson.Biomes, "A New Biome", "DEEPER",
                "Every three floors the den changes: new creatures, new rooms and a new boss at the end.",
                "The creatures below know more moves and hit harder.",
                "The Codex lists each biome and who lives there."));
            Add(Discovery(DiscoveryLesson.Legacy, "The Legacy", "INHERIT",
                "Every deed of the house earns legacy: a deeper floor, a boss felled, a feat, each descent.",
                "Spend it below the Manor's buildings on boons every heir after is born with.",
                "Legacy is never lost. The deeper the house goes, the more it leaves."));
            Add(Discovery(DiscoveryLesson.BossSpoils, "Boss Spoils", "TAKE",
                "A felled boss leaves its spoils: more attack for the rest of the descent and a draught of health.",
                "Each boss adds more. A sworn pact takes them away."));
            Add(Discovery(DiscoveryLesson.SecondWind, "Second Wind", "RISE",
                "The legacy's Second Wind turned a killing blow aside: you stand at half your health.",
                "It comes once a descent. The next killing blow is the last."));

            // Den events and the later genes (DenLessons.cs).
            foreach (var lesson in DenLessons.Build()) Add(lesson);
        }

        /// <summary>Every lesson the Codex lists from the start, sealed or read. <see cref="Secrets"/> are not among them.</summary>
        public static IReadOnlyList<Lesson> All => Ordered;

        /// <summary>
        /// Lessons that are not in <see cref="All"/>: the Codex has no row for one,
        /// sealed or not, and does not count it, until the family has read it
        /// (<see cref="CodexKnowledge.ListedLessons"/>). The secret boss's is the only one.
        /// </summary>
        public static IReadOnlyList<Lesson> Secrets => Hidden;

        public static Lesson Get(string id) => ById.TryGetValue(id, out var lesson) ? lesson : null;

        public static Lesson For(BasicLesson basic) => ById[BasicId(basic)];

        /// <summary>The first-use tip of a class active; null for <see cref="AbilityId.None"/> or an active with no tip yet.</summary>
        public static Lesson For(AbilityId ability) =>
            ability != AbilityId.None && Enum.TryParse(ability.ToString(), out BasicLesson basic) && Enum.IsDefined(typeof(BasicLesson), basic) ? Get(BasicId(basic)) : null;

        public static Lesson For(PatternId pattern) => ById[AttackId(pattern)];

        public static Lesson For(EliteTrait trait) => ById[TraitId(trait)];

        public static Lesson For(MinigameId room) => ById[RoomId(room)];

        public static Lesson For(GameModeId mode) => ById[ModeId(mode)];

        public static Lesson For(GearLesson gear) => ById[GearId(gear)];

        public static Lesson For(FamilyLesson family) => ById[FamilyId(family)];

        public static string FamilyId(FamilyLesson family) => "family:" + family;

        public static Lesson For(DiscoveryLesson discovery) => ById[DiscoveryId(discovery)];

        public static string DiscoveryId(DiscoveryLesson discovery) => "discovery:" + discovery;

        private static Lesson Discovery(DiscoveryLesson discovery, string title, string verb, params string[] lines) =>
            new Lesson(DiscoveryId(discovery), LessonKind.Discovery, title, verb, lines);

        /// <summary>Picture keys for the living family's lessons (the game draws each).</summary>
        public const string FamilyTreePicture = "family-tree";

        public const string MarriedInPicture = "married-in";

        public const string MightPicture = "might";

        public const string MatchPicture = "match";

        public const string ChroniclePicture = "chronicle";

        /// <summary>The tree's views: a folded branch opening into its people.</summary>
        public const string TreeViewsPicture = "tree-views";

        /// <summary>Two matches side by side: a cousin's ring doubling the house's genes, an outsider's ring bringing a new one.</summary>
        public const string HouseMatchPicture = "house-match";

        /// <summary>A teacher and a younger pupil, the lesson passing along the link season by season.</summary>
        public const string TrainingPicture = "training";

        /// <summary>A card gaining a mark: a fallen parent's crossed swords, the house's hearth.</summary>
        public const string MarksPicture = "marks";

        /// <summary>The picture of a descent kept when the game closed: the heir on the stairs, the dark, the heir still there.</summary>
        public const string ResumePicture = "resume";

        private static Lesson Family(FamilyLesson family, string title, string verb, string picture, params string[] lines) =>
            new Lesson(FamilyId(family), LessonKind.Family, title, verb, lines) { Picture = picture };

        public static string GearId(GearLesson gear) => "gear:" + gear;

        public static Lesson For(LiveLesson live) => ById[LiveId(live)];

        public static string LiveId(LiveLesson live) => "live:" + live;

        private static Lesson Live(LiveLesson live, string title, string verb, params string[] lines) =>
            new Lesson(LiveId(live), LessonKind.Live, title, verb, lines);

        public static Lesson For(PactLesson pact) => ById[PactId(pact)];

        public static string PactId(PactLesson pact) => "pact:" + pact;

        private static Lesson Pact(PactLesson pact, string title, string verb, params string[] lines) =>
            new Lesson(PactId(pact), LessonKind.Pact, title, verb, lines);

        private static Lesson Gear(GearLesson gear, string title, string verb, params string[] lines) =>
            new Lesson(GearId(gear), LessonKind.Gear, title, verb, lines);

        /// <summary>The lesson a boss brings on top of the Bosses lesson; null for a boss that has none.</summary>
        public static Lesson For(BossId boss) => Get(BossLessonId(boss));

        /// <summary>The trait lessons an enemy with <paramref name="traits"/> teaches.</summary>
        public static IEnumerable<Lesson> TraitsOf(EnemyTraits traits)
        {
            if (traits == null) yield break;
            foreach (EliteTrait trait in Enum.GetValues(typeof(EliteTrait)))
                if (EliteRules.Has(traits, trait)) yield return For(trait);
        }

        public static string BasicId(BasicLesson basic) => "basics:" + basic;

        public static string AttackId(PatternId pattern) => "attack:" + pattern;

        public static string TraitId(EliteTrait trait) => "trait:" + trait;

        public static string RoomId(MinigameId room) => "room:" + room;

        public static string ModeId(GameModeId mode) => "mode:" + mode;

        public static string BossLessonId(BossId boss) => "boss:" + boss;

        private static Lesson Mode(GameModeId mode, string verb, params string[] lines) =>
            new Lesson(ModeId(mode), LessonKind.Mode, ModeCatalog.Get(mode).Name, verb, lines);

        private static Lesson Basic(BasicLesson basic, string title, string verb, params string[] lines) =>
            new Lesson(BasicId(basic), LessonKind.Basics, title, verb, lines);

        private static Lesson Attack(PatternId pattern, params string[] lines)
        {
            var info = PatternCatalog.Info(pattern);
            return new Lesson(AttackId(pattern), LessonKind.Attack, info.Name, info.Verb, lines);
        }

        private static Lesson Trait(EliteTrait trait, string title, string verb, params string[] lines) =>
            new Lesson(TraitId(trait), LessonKind.Trait, title, verb, lines);

        private static void Add(Lesson lesson)
        {
            ById.Add(lesson.Id, lesson);
            Ordered.Add(lesson);
        }

        private static void AddSecret(BossId boss, string verb, params string[] lines)
        {
            var lesson = new Lesson(BossLessonId(boss), LessonKind.Boss, BossCatalog.Get(boss).Name, verb, lines) { Boss = boss };
            ById.Add(lesson.Id, lesson);
            Hidden.Add(lesson);
        }
    }
}
