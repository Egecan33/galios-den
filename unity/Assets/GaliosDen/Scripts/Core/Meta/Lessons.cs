using System;
using System.Collections.Generic;
using GaliosDen.Core.Combat.Patterns;
using GaliosDen.Core.Minigames;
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
    }

    /// <summary>Every lesson in the game, in the order the Codex shows them.</summary>
    public static class LessonCatalog
    {
        private static readonly Dictionary<string, Lesson> ById = new Dictionary<string, Lesson>();
        private static readonly List<Lesson> Ordered = new List<Lesson>();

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
                "Follow the drum and tap on the beat where it would close.",
                "Trust the sound, not your eyes."));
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
                "Listen, then tap the same rhythm back.",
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

            // The event rooms (the HUD adds this floor's numbers when the room opens).
            foreach (var info in MinigameCatalog.All)
                Add(new Lesson(RoomId(info.Id), LessonKind.Room, info.RoomName, info.Verb, info.RuleLine, info.RewardText));
        }

        public static IReadOnlyList<Lesson> All => Ordered;

        public static Lesson Get(string id) => ById.TryGetValue(id, out var lesson) ? lesson : null;

        public static Lesson For(BasicLesson basic) => ById[BasicId(basic)];

        public static Lesson For(PatternId pattern) => ById[AttackId(pattern)];

        public static Lesson For(EliteTrait trait) => ById[TraitId(trait)];

        public static Lesson For(MinigameId room) => ById[RoomId(room)];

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
    }
}
