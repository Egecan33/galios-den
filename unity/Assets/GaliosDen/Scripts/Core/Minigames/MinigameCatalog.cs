using System;
using System.Collections.Generic;
using GaliosDen.Core.Combat.Patterns;

namespace GaliosDen.Core.Minigames
{
    /// <summary>How an event room presents its minigame: the room card, the HUD verb and the result screen.</summary>
    public sealed class MinigameInfo
    {
        public MinigameInfo(MinigameId id, string roomName, string gameName, string verb, string ruleLine, string rewardText, InputKind input)
        {
            Id = id;
            RoomName = roomName;
            GameName = gameName;
            Verb = verb;
            RuleLine = ruleLine;
            RewardText = rewardText;
            Input = input;
            IconKey = "minigame." + id.ToString().ToLowerInvariant();
        }

        public MinigameId Id { get; }

        /// <summary>The room the door opens on, as the map and the room card name it.</summary>
        public string RoomName { get; }

        public string GameName { get; }

        /// <summary>The word shown while the minigame runs.</summary>
        public string Verb { get; }

        /// <summary>One plain sentence a child understands, shown on the room card.</summary>
        public string RuleLine { get; }

        /// <summary>What Perfect, Good and a failure pay, for the room card and the codex.</summary>
        public string RewardText { get; }

        public InputKind Input { get; }

        /// <summary>The sprite or icon id the views look up.</summary>
        public string IconKey { get; }
    }

    /// <summary>Presentation data for the nine event-room minigames, in <see cref="MinigameId"/> order (DESIGN, "Minigames").</summary>
    public static class MinigameCatalog
    {
        private static readonly MinigameInfo[] Infos =
        {
            new MinigameInfo(MinigameId.Lockpick, "Treasure Chest", "Lockpick", "TAP",
                "Tap as the pick crosses the gold mark to set each of the three pins.",
                "Perfect: 40 gold per floor and a potion. Good: 40 gold per floor. Fail: the chest bites for 10% of your health.",
                InputKind.Tap),
            new MinigameInfo(MinigameId.SpikeRun, "Trap Corridor", "Spike Run", "DRAG",
                "Drag your hero between the lanes to grab the coins and miss the spikes.",
                "Perfect: the coins and 20 gold per floor for no hits. Good: the coins. Fail: each spike costs 8% of your health.",
                InputKind.Drag),
            new MinigameInfo(MinigameId.RuneDoor, "Rune Door", "Rune Door", "TRACE",
                "Trace the three runes one after another before each one fades.",
                "Perfect: a rage potion and 60 gold per floor. Good: 60 gold per floor. Fail: the door stays shut.",
                InputKind.Trace),
            new MinigameInfo(MinigameId.Brew, "Alchemist's Table", "Brew", "REPEAT",
                "Watch the flasks light up, each with its own note, then tap them back in the same order.",
                "Perfect: 2 health potions. Good: 1 health potion. Fail: the brew fizzles.",
                InputKind.Memory),
            new MinigameInfo(MinigameId.RatChase, "Rat Hole", "Rat Chase", "CATCH",
                "Tap the Gold Rat five times before it gets away.",
                "Perfect: 80 gold per floor. Good: 40 gold per floor for a full catch, less for fewer. Fail: nothing.",
                InputKind.Target),
            new MinigameInfo(MinigameId.Temper, "Forge Anvil", "Temper", "HAMMER",
                "Count in with the drum and the rings, then tap on each of the eight beats to hammer the blade.",
                "Perfect: +6 attack for the run. Good: +3 attack for the run. Fail: nothing.",
                InputKind.Rhythm),
            new MinigameInfo(MinigameId.SkullCups, "Gambler's Table", "Skull Cups", "FOLLOW",
                "Watch the coin go under a skull cup, follow it through the shuffle, then tap that cup.",
                "Perfect: 80 gold per floor for all three rounds. Good: 40 gold per floor for two. Fail: nothing.",
                InputKind.Target),
            new MinigameInfo(MinigameId.DartHall, "Dart Gallery", "Dart Gallery", "DEFLECT",
                "Swipe toward each dart as it flies in to knock it away.",
                "Perfect: 50 gold per floor and a rage potion. Good: 50 gold per floor. Fail: each dart costs 4% of your health.",
                InputKind.Swipe),
            new MinigameInfo(MinigameId.ChainHaul, "Sunken Chest", "Chain Haul", "HAUL",
                "Hold to haul the chest up; as the winch ticks higher and the needle climbs, let go before the chain snaps.",
                "Perfect: +3 attack for the run and a health potion. Good: +1 attack for the run. Fail: the chest sinks.",
                InputKind.Hold),
        };

        public static IReadOnlyList<MinigameInfo> All => Infos;

        public static MinigameInfo Info(MinigameId id)
        {
            int index = (int)id;
            if (index < 0 || index >= Infos.Length) throw new ArgumentOutOfRangeException(nameof(id), id, null);
            return Infos[index];
        }
    }
}
