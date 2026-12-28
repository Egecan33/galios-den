using System;
using System.Collections.Generic;

namespace GaliosDen.Core.Combat.Patterns
{
    /// <summary>What the player's hand does in a challenge; the HUD and the codex pick an icon from it.</summary>
    public enum InputKind
    {
        Tap,
        Hold,
        Swipe,
        Mash,
        Wiggle,
        Trace,
        Rhythm,
        Drag,
        Flick,
        Target,
        Memory,
    }

    /// <summary>How a pattern is presented: the HUD's verb over the enemy and the codex entry.</summary>
    public sealed class PatternInfo
    {
        public PatternInfo(PatternId id, string name, string verb, string howTo, InputKind input, bool canParry, bool canDodge, string byKeys = null)
        {
            Id = id;
            Name = name;
            Verb = verb;
            HowTo = howTo;
            HowToByKeys = byKeys ?? howTo;
            Input = input;
            CanParry = canParry;
            CanDodge = canDodge;
            IconKey = "pattern." + id.ToString().ToLowerInvariant();
        }

        public PatternId Id { get; }

        public string Name { get; }

        /// <summary>The word shown over the enemy as the attack starts. Sweep's challenge adds its arrow.</summary>
        public string Verb { get; }

        /// <summary>One plain sentence a child understands, for the first-meeting card and the codex.</summary>
        public string HowTo { get; }

        /// <summary>The same sentence for a keyboard or a controller: nothing in it asks for a finger.</summary>
        public string HowToByKeys { get; }

        /// <summary>The sprite or icon id the views look up.</summary>
        public string IconKey { get; }

        public InputKind Input { get; }

        /// <summary>The attack can be parried, so a fully parried combo with it can stagger the enemy.</summary>
        public bool CanParry { get; }

        public bool CanDodge { get; }

        /// <summary>Not an enemy attack: Weak Spot is shown on the hero's turn instead of the slash chain.</summary>
        public bool IsHeroTurn => !CanParry && !CanDodge;
    }

    /// <summary>Presentation data for the fourteen patterns, in <see cref="PatternId"/> order.</summary>
    public static class PatternCatalog
    {
        private static readonly PatternInfo[] Infos =
        {
            new PatternInfo(PatternId.Strike, "Strike", "TAP", "Tap just as the ring closes, or swipe to jump out of the way.", InputKind.Tap, true, true, "Press just as the ring closes, or press an arrow to jump out of the way."),
            new PatternInfo(PatternId.Heavy, "Heavy Slam", "SWIPE", "The red ring is too heavy to block, so swipe out of the way as it closes.", InputKind.Swipe, false, true, "The red ring is too heavy to block, so press an arrow to jump clear as it closes."),
            new PatternInfo(PatternId.Feint, "Feint", "WAIT… TAP", "Do not touch the first ring when it breaks, then answer the quick one.", InputKind.Tap, true, true),
            new PatternInfo(PatternId.Shadow, "Shadow Strike", "TAP", "The ring hides halfway: trust the drum, not your eyes, and tap on the deep dum (with the sound off, its beats ripple).", InputKind.Tap, true, true, "The ring hides halfway: trust the drum, not your eyes, and press on the deep dum (with the sound off, its beats ripple)."),
            new PatternInfo(PatternId.Twin, "Twin Strike", "TAP TAP", "Two rings come one after the other, so answer each one as it closes.", InputKind.Tap, true, true),
            new PatternInfo(PatternId.Charge, "Charge", "HOLD", "Hold your finger down and let go when the gold bar reaches the line.", InputKind.Hold, true, false, "Press and hold, and let go when the gold bar reaches the line."),
            new PatternInfo(PatternId.Sweep, "Sweep", "SWIPE", "Swipe the way the arrow points just as the blow lands.", InputKind.Swipe, false, true, "Press the arrow you are shown just as the blow lands."),
            new PatternInfo(PatternId.Flurry, "Flurry", "MASH", "Tap as fast as you can to fill your guard before the jabs stop.", InputKind.Mash, true, true, "Press as fast as you can to fill your guard before the jabs stop."),
            new PatternInfo(PatternId.Grapple, "Grapple", "WIGGLE", "Tap the left side, then the right side, again and again to break free.", InputKind.Wiggle, true, true, "Press left, then right, again and again to break free."),
            new PatternInfo(PatternId.Sigil, "Sigil", "TRACE", "Draw through the dots in order without lifting your finger.", InputKind.Trace, true, true, "Follow the dots in order with the arrows."),
            new PatternInfo(PatternId.Chant, "Chant", "REPEAT", "Listen to the drum (each beat flares too), then tap the same rhythm back.", InputKind.Rhythm, true, true, "Listen to the drum (each beat flares too), then press the same rhythm back."),
            new PatternInfo(PatternId.Volley, "Volley", "DODGE", "Drag your hero out of the glowing lanes before the bolts land.", InputKind.Drag, false, true, "Step out of the glowing lanes with the arrows before the bolts land."),
            new PatternInfo(PatternId.Bomb, "Bomb", "FLICK", "Press on the bomb and swipe up to throw it back.", InputKind.Flick, true, false, "Press up to throw the bomb back."),
            new PatternInfo(PatternId.WeakSpot, "Weak Spot", "HIT THE SPOT", "On your turn, tap the glowing spot before it closes.", InputKind.Target, false, false, "On your turn, move the crosshair to the glowing spot and strike before it closes."),
        };

        public static IReadOnlyList<PatternInfo> All => Infos;

        public static PatternInfo Info(PatternId id)
        {
            int index = (int)id;
            if (index < 0 || index >= Infos.Length) throw new ArgumentOutOfRangeException(nameof(id), id, null);
            return Infos[index];
        }
    }
}
